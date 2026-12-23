package com.vu.smartattendance

import android.annotation.SuppressLint
import android.app.*
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.location.LocationManager
import android.os.Build
import android.os.IBinder
import android.os.SystemClock
import androidx.core.app.NotificationCompat
import com.google.android.gms.location.LocationServices
import com.google.android.gms.location.Priority
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import java.time.Instant
import java.util.UUID

class AlarmReceiver : BroadcastReceiver() {
    override fun onReceive(context: Context, intent: Intent?) {
        val serviceIntent = Intent(context, TrackingService::class.java).apply {
            action = "ACTION_CAPTURE_TICK"
        }
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            context.startForegroundService(serviceIntent)
        } else {
            context.startService(serviceIntent)
        }
    }
}

class TrackingService : Service() {
    override fun onBind(intent: Intent?): IBinder? = null

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        startForeground(101, buildNotification("Smart Attendance tracking active (every 5 min)"))
        scheduleNextAlarm(this)
        if (intent?.action == "ACTION_CAPTURE_TICK") {
            captureAndSendLocation()
        }
        return START_STICKY
    }

    @SuppressLint("MissingPermission")
    private fun captureAndSendLocation() {
        val session = SessionManager(this)
        val attId = session.getAttendanceId()
        val token = session.getToken()
        if (attId <= 0 || token.isEmpty()) return

        val lm = getSystemService(Context.LOCATION_SERVICE) as LocationManager
        val gpsOn = lm.isProviderEnabled(LocationManager.GPS_PROVIDER) || lm.isProviderEnabled(LocationManager.NETWORK_PROVIDER)
        val nowIso = Instant.now().toString()
        val recordId = UUID.randomUUID().toString()

        if (!gpsOn) {
            updateNotification("Alert: GPS is OFF! Turn on Location.")
            session.updateLastLocation(null, null, "OFF")
            sendOrQueue(session, attId, null, null, nowIso, "OFF", recordId)
            return
        }

        val fused = LocationServices.getFusedLocationProviderClient(this)
        fused.getCurrentLocation(Priority.PRIORITY_HIGH_ACCURACY, null)
            .addOnSuccessListener { loc ->
                val lat = loc?.latitude
                val lng = loc?.longitude
                session.updateLastLocation(lat, lng, "ON")
                updateNotification("Last tracked: $lat, $lng")
                sendOrQueue(session, attId, lat, lng, nowIso, "ON", recordId)
            }
    }

    private fun sendOrQueue(
        session: SessionManager,
        attId: Int,
        lat: Double?,
        lng: Double?,
        nowIso: String,
        gpsStatus: String,
        recordId: String
    ) {
        CoroutineScope(Dispatchers.IO).launch {
            val dto = LocationDto(attId, lat, lng, nowIso, gpsStatus, recordId)
            try {
                val res = ApiService.create().postLocations("Bearer ${session.getToken()}", listOf(dto))
                if (!res.isSuccessful) queueOffline(dto)
            } catch (_: Exception) {
                queueOffline(dto)
            }
        }
    }

    private fun queueOffline(dto: LocationDto) {
        OfflineDbHelper(this).insert(
            PendingRecord(dto.clientRecordId, "LOCATION", dto.attendanceId, dto.latitude, dto.longitude, dto.recordedAt, dto.gpsStatus, null)
        )
        SyncWorker.enqueueNow(this)
    }

    private fun buildNotification(text: String): Notification {
        val channelId = "tracking_channel"
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            val channel = NotificationChannel(channelId, "Location Tracking", NotificationManager.IMPORTANCE_LOW)
            getSystemService(NotificationManager::class.java).createNotificationChannel(channel)
        }
        return NotificationCompat.Builder(this, channelId)
            .setContentTitle("Smart Attendance")
            .setContentText(text)
            .setSmallIcon(android.R.drawable.ic_menu_mylocation)
            .setOngoing(true)
            .build()
    }

    private fun updateNotification(text: String) {
        getSystemService(NotificationManager::class.java).notify(101, buildNotification(text))
    }

    companion object {
        private const val INTERVAL_MS = 5 * 60 * 1000L // 5 minutes

        fun start(context: Context) {
            val intent = Intent(context, TrackingService::class.java).apply { action = "ACTION_CAPTURE_TICK" }
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) context.startForegroundService(intent)
            else context.startService(intent)
        }

        fun stop(context: Context) {
            val am = context.getSystemService(Context.ALARM_SERVICE) as AlarmManager
            val pi = PendingIntent.getBroadcast(
                context, 200, Intent(context, AlarmReceiver::class.java),
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
            )
            am.cancel(pi)
            context.stopService(Intent(context, TrackingService::class.java))
        }

        fun scheduleNextAlarm(context: Context) {
            val am = context.getSystemService(Context.ALARM_SERVICE) as AlarmManager
            val pi = PendingIntent.getBroadcast(
                context, 200, Intent(context, AlarmReceiver::class.java),
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
            )
            val triggerAt = SystemClock.elapsedRealtime() + INTERVAL_MS
            am.setAndAllowWhileIdle(AlarmManager.ELAPSED_REALTIME_WAKEUP, triggerAt, pi)
        }
    }
}
