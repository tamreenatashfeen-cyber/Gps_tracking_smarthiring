package com.vu.smartattendance

import android.Manifest
import android.annotation.SuppressLint
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.graphics.BitmapFactory
import android.location.LocationManager
import android.os.Bundle
import android.view.View
import android.widget.Toast
import androidx.appcompat.app.AppCompatActivity
import androidx.camera.core.*
import androidx.camera.lifecycle.ProcessCameraProvider
import androidx.core.content.ContextCompat
import androidx.lifecycle.lifecycleScope
import com.google.android.gms.location.LocationServices
import com.google.android.gms.location.Priority
import com.vu.smartattendance.databinding.ActivityCaptureBinding
import kotlinx.coroutines.launch
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.MultipartBody
import okhttp3.RequestBody.Companion.asRequestBody
import okhttp3.RequestBody.Companion.toRequestBody
import java.io.File
import java.time.Instant
import java.util.UUID

class CaptureActivity : AppCompatActivity() {
    private lateinit var binding: ActivityCaptureBinding
    private lateinit var session: SessionManager
    private var imageCapture: ImageCapture? = null
    private var capturedFile: File? = null
    private var latitude: Double? = null
    private var longitude: Double? = null
    private var mode: String = "LOGIN"

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        binding = ActivityCaptureBinding.inflate(layoutInflater)
        setContentView(binding.root)

        session = SessionManager(this)
        mode = intent.getStringExtra("MODE") ?: "LOGIN"
        binding.tvCaptureTitle.text = if (mode == "LOGIN") "Mark Login (Selfie + GPS)" else "Mark Logout (Selfie + GPS)"

        if (!hasPermissions() || !isGpsEnabled()) {
            Toast.makeText(this, "Camera permission and GPS must be ON to mark attendance.", Toast.LENGTH_LONG).show()
            finish()
            return
        }

        startCamera()
        fetchLocation()

        binding.btnCapture.setOnClickListener { takePhoto() }
        binding.btnRetake.setOnClickListener { resetCameraUI() }
        binding.btnSubmit.setOnClickListener { submitAttendance() }
    }

    private fun hasPermissions(): Boolean {
        val cam = ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED
        val loc = ContextCompat.checkSelfPermission(this, Manifest.permission.ACCESS_FINE_LOCATION) == PackageManager.PERMISSION_GRANTED
        return cam && loc
    }

    private fun isGpsEnabled(): Boolean {
        val lm = getSystemService(Context.LOCATION_SERVICE) as LocationManager
        return lm.isProviderEnabled(LocationManager.GPS_PROVIDER) || lm.isProviderEnabled(LocationManager.NETWORK_PROVIDER)
    }

    private fun startCamera() {
        val cameraProviderFuture = ProcessCameraProvider.getInstance(this)
        cameraProviderFuture.addListener({
            val cameraProvider = cameraProviderFuture.get()
            val preview = Preview.Builder().build().also {
                it.setSurfaceProvider(binding.previewView.surfaceProvider)
            }
            imageCapture = ImageCapture.Builder().setCaptureMode(ImageCapture.CAPTURE_MODE_MINIMIZE_LATENCY).build()
            val selector = if (cameraProvider.hasCamera(CameraSelector.DEFAULT_FRONT_CAMERA))
                CameraSelector.DEFAULT_FRONT_CAMERA else CameraSelector.DEFAULT_BACK_CAMERA

            cameraProvider.unbindAll()
            cameraProvider.bindToLifecycle(this, selector, preview, imageCapture)
        }, ContextCompat.getMainExecutor(this))
    }

    @SuppressLint("MissingPermission")
    private fun fetchLocation() {
        val client = LocationServices.getFusedLocationProviderClient(this)
        client.getCurrentLocation(Priority.PRIORITY_HIGH_ACCURACY, null)
            .addOnSuccessListener { loc ->
                if (loc != null) {
                    latitude = loc.latitude
                    longitude = loc.longitude
                    binding.tvGpsInfo.text = "GPS: ${loc.latitude}, ${loc.longitude}"
                } else {
                    binding.tvGpsInfo.text = "Unable to lock GPS. Step outside and retry."
                }
            }
    }

    private fun takePhoto() {
        val capture = imageCapture ?: return
        val photoFile = File(filesDir, "${mode}_${System.currentTimeMillis()}.jpg")
        val outputOptions = ImageCapture.OutputFileOptions.Builder(photoFile).build()

        capture.takePicture(outputOptions, ContextCompat.getMainExecutor(this),
            object : ImageCapture.OnImageSavedCallback {
                override fun onImageSaved(outputFileResults: ImageCapture.OutputFileResults) {
                    capturedFile = photoFile
                    binding.ivCaptured.setImageBitmap(BitmapFactory.decodeFile(photoFile.absolutePath))
                    binding.previewView.visibility = View.GONE
                    binding.ivCaptured.visibility = View.VISIBLE
                    binding.btnCapture.visibility = View.GONE
                    binding.btnRetake.visibility = View.VISIBLE
                    binding.btnSubmit.visibility = View.VISIBLE
                }
                override fun onError(exception: ImageCaptureException) {
                    Toast.makeText(this@CaptureActivity, "Capture failed: ${exception.message}", Toast.LENGTH_SHORT).show()
                }
            })
    }

    private fun resetCameraUI() {
        capturedFile?.delete()
        capturedFile = null
        binding.ivCaptured.visibility = View.GONE
        binding.previewView.visibility = View.VISIBLE
        binding.btnCapture.visibility = View.VISIBLE
        binding.btnRetake.visibility = View.GONE
        binding.btnSubmit.visibility = View.GONE
    }

    private fun submitAttendance() {
        val file = capturedFile ?: return
        val lat = latitude
        val lng = longitude
        if (lat == null || lng == null) {
            Toast.makeText(this, "Waiting for GPS fix before submitting.", Toast.LENGTH_SHORT).show()
            fetchLocation()
            return
        }

        binding.btnSubmit.isEnabled = false
        val nowIso = Instant.now().toString()
        val clientRecordId = UUID.randomUUID().toString()
        val auth = "Bearer ${session.getToken()}"

        lifecycleScope.launch {
            try {
                val reqFile = file.asRequestBody("image/jpeg".toMediaType())
                val part = MultipartBody.Part.createFormData("Photo", file.name, reqFile)
                val latBody = lat.toString().toRequestBody("text/plain".toMediaType())
                val lngBody = lng.toString().toRequestBody("text/plain".toMediaType())
                val timeBody = nowIso.toRequestBody("text/plain".toMediaType())
                val idBody = clientRecordId.toRequestBody("text/plain".toMediaType())

                val api = ApiService.create()
                val res = if (mode == "LOGIN")
                    api.markLogin(auth, part, latBody, lngBody, timeBody, idBody)
                else
                    api.markLogout(auth, part, latBody, lngBody, timeBody, idBody)

                if (res.isSuccessful && res.body() != null) {
                    file.delete()
                    onSuccessAfterSubmit(res.body()!!.attendanceId, nowIso, lat, lng)
                } else {
                    saveOfflineAndProceed(file, lat, lng, nowIso, clientRecordId)
                }
            } catch (_: Exception) {
                saveOfflineAndProceed(file, lat, lng, nowIso, clientRecordId)
            }
        }
    }

    private fun saveOfflineAndProceed(file: File, lat: Double, lng: Double, nowIso: String, clientRecordId: String) {
        OfflineDbHelper(this).insert(
            PendingRecord(
                clientRecordId = clientRecordId,
                recordType = mode,
                attendanceId = session.getAttendanceId(),
                latitude = lat,
                longitude = lng,
                recordedAt = nowIso,
                gpsStatus = "ON",
                photoPath = file.absolutePath
            )
        )
        SyncWorker.enqueueNow(this)
        Toast.makeText(this, "Saved offline. Will sync automatically when online.", Toast.LENGTH_LONG).show()
        onSuccessAfterSubmit(session.getAttendanceId(), nowIso, lat, lng)
    }

    private fun onSuccessAfterSubmit(attendanceId: Int, nowIso: String, lat: Double, lng: Double) {
        if (mode == "LOGIN") {
            session.setAttendanceSession(attendanceId, nowIso)
            session.updateLastLocation(lat, lng, "ON")
            TrackingService.start(this)
            startActivity(Intent(this, HomeActivity::class.java))
        } else {
            TrackingService.stop(this)
            session.clearSession()
            startActivity(Intent(this, LoginActivity::class.java))
        }
        finish()
    }
}
