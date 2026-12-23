package com.vu.smartattendance

import android.content.ContentValues
import android.content.Context
import android.database.sqlite.SQLiteDatabase
import android.database.sqlite.SQLiteOpenHelper
import androidx.work.*
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.MultipartBody
import okhttp3.RequestBody.Companion.asRequestBody
import okhttp3.RequestBody.Companion.toRequestBody
import java.io.File

data class PendingRecord(
    val clientRecordId: String,
    val recordType: String,
    val attendanceId: Int,
    val latitude: Double?,
    val longitude: Double?,
    val recordedAt: String,
    val gpsStatus: String,
    val photoPath: String?
)

class OfflineDbHelper(context: Context) :
    SQLiteOpenHelper(context.applicationContext, "smart_attendance_offline.db", null, 1) {

    override fun onCreate(db: SQLiteDatabase) {
        db.execSQL(
            """
            CREATE TABLE pending_records (
                clientRecordId TEXT PRIMARY KEY,
                recordType TEXT NOT NULL,
                attendanceId INTEGER NOT NULL,
                latitude REAL,
                longitude REAL,
                recordedAt TEXT NOT NULL,
                gpsStatus TEXT NOT NULL,
                photoPath TEXT
            )
            """.trimIndent()
        )
    }

    override fun onUpgrade(db: SQLiteDatabase, oldVersion: Int, newVersion: Int) {}

    fun insert(record: PendingRecord) {
        val cv = ContentValues().apply {
            put("clientRecordId", record.clientRecordId)
            put("recordType", record.recordType)
            put("attendanceId", record.attendanceId)
            if (record.latitude != null) put("latitude", record.latitude) else putNull("latitude")
            if (record.longitude != null) put("longitude", record.longitude) else putNull("longitude")
            put("recordedAt", record.recordedAt)
            put("gpsStatus", record.gpsStatus)
            put("photoPath", record.photoPath)
        }
        writableDatabase.insertWithOnConflict("pending_records", null, cv, SQLiteDatabase.CONFLICT_REPLACE)
    }

    fun getAll(): List<PendingRecord> {
        val list = mutableListOf<PendingRecord>()
        val cursor = readableDatabase.rawQuery("SELECT * FROM pending_records ORDER BY recordedAt ASC", null)
        cursor.use {
            while (it.moveToNext()) {
                val lat = if (it.isNull(3)) null else it.getDouble(3)
                val lng = if (it.isNull(4)) null else it.getDouble(4)
                list.add(
                    PendingRecord(
                        clientRecordId = it.getString(0),
                        recordType = it.getString(1),
                        attendanceId = it.getInt(2),
                        latitude = lat,
                        longitude = lng,
                        recordedAt = it.getString(5),
                        gpsStatus = it.getString(6),
                        photoPath = it.getString(7)
                    )
                )
            }
        }
        return list
    }

    fun deleteById(id: String) {
        writableDatabase.delete("pending_records", "clientRecordId = ?", arrayOf(id))
    }

    fun count(): Int {
        val cursor = readableDatabase.rawQuery("SELECT COUNT(*) FROM pending_records", null)
        cursor.use {
            return if (it.moveToFirst()) it.getInt(0) else 0
        }
    }
}

class SyncWorker(context: Context, params: WorkerParameters) : CoroutineWorker(context, params) {
    override suspend fun doWork(): Result {
        val session = SessionManager(applicationContext)
        val token = session.getToken()
        if (token.isEmpty()) return Result.success()

        val auth = "Bearer $token"
        val db = OfflineDbHelper(applicationContext)
        val api = ApiService.create()

        for (item in db.getAll()) {
            try {
                when (item.recordType) {
                    "LOCATION" -> {
                        val res = api.postLocations(
                            auth,
                            listOf(
                                LocationDto(
                                    item.attendanceId,
                                    item.latitude,
                                    item.longitude,
                                    item.recordedAt,
                                    item.gpsStatus,
                                    item.clientRecordId
                                )
                            )
                        )
                        if (res.isSuccessful) db.deleteById(item.clientRecordId)
                    }
                    "LOGIN", "LOGOUT" -> {
                        val file = item.photoPath?.let { File(it) } ?: continue
                        if (!file.exists()) {
                            db.deleteById(item.clientRecordId)
                            continue
                        }
                        val reqFile = file.asRequestBody("image/jpeg".toMediaType())
                        val part = MultipartBody.Part.createFormData("Photo", file.name, reqFile)
                        val latBody = (item.latitude ?: 0.0).toString().toRequestBody("text/plain".toMediaType())
                        val lngBody = (item.longitude ?: 0.0).toString().toRequestBody("text/plain".toMediaType())
                        val timeBody = item.recordedAt.toRequestBody("text/plain".toMediaType())
                        val idBody = item.clientRecordId.toRequestBody("text/plain".toMediaType())

                        val res = if (item.recordType == "LOGIN")
                            api.markLogin(auth, part, latBody, lngBody, timeBody, idBody)
                        else
                            api.markLogout(auth, part, latBody, lngBody, timeBody, idBody)

                        if (res.isSuccessful) {
                            res.body()?.let {
                                if (item.recordType == "LOGIN") {
                                    session.setAttendanceSession(it.attendanceId, item.recordedAt)
                                }
                            }
                            db.deleteById(item.clientRecordId)
                            file.delete()
                        }
                    }
                }
            } catch (_: Exception) {
                return Result.retry()
            }
        }
        return Result.success()
    }

    companion object {
        fun enqueueNow(context: Context) {
            val req = OneTimeWorkRequestBuilder<SyncWorker>()
                .setConstraints(Constraints.Builder().setRequiredNetworkType(NetworkType.CONNECTED).build())
                .build()
            WorkManager.getInstance(context).enqueueUniqueWork("sync_attendance", ExistingWorkPolicy.REPLACE, req)
        }
    }
}
