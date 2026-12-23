package com.vu.smartattendance

import android.content.Intent
import android.os.Bundle
import android.widget.Toast
import androidx.appcompat.app.AppCompatActivity
import com.vu.smartattendance.databinding.ActivityHomeBinding
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter

class HomeActivity : AppCompatActivity() {
    private lateinit var binding: ActivityHomeBinding
    private lateinit var session: SessionManager

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        binding = ActivityHomeBinding.inflate(layoutInflater)
        setContentView(binding.root)

        session = SessionManager(this)
        binding.tvWelcome.text = "${session.getName()} (${session.getEmpId()})"
        binding.tvLoginTime.text = "Clocked In: ${formatReadableTime(session.getLoginTime())}"

        binding.btnSyncNow.setOnClickListener {
            SyncWorker.enqueueNow(this)
            Toast.makeText(this, "Syncing records with server...", Toast.LENGTH_SHORT).show()
            binding.root.postDelayed({ refreshUI() }, 1500)
        }

        binding.btnLogout.setOnClickListener {
            val intent = Intent(this, CaptureActivity::class.java)
            intent.putExtra("MODE", "LOGOUT")
            startActivity(intent)
        }

        binding.btnSwitchAccount.setOnClickListener {
            TrackingService.stop(this)
            session.clearSession()
            startActivity(Intent(this, LoginActivity::class.java))
            finish()
        }
    }

    override fun onResume() {
        super.onResume()
        refreshUI()
    }

    private fun refreshUI() {
        binding.tvLastLocation.text = session.getLastLocation()
        val count = OfflineDbHelper(this).count()
        binding.tvPendingCount.text = if (count == 0) "All records synced online" else "$count pending offline record(s)"
    }

    private fun formatReadableTime(iso: String): String {
        return try {
            val instant = Instant.parse(iso)
            val formatter = DateTimeFormatter.ofPattern("MMM dd, yyyy • hh:mm a")
                .withZone(ZoneId.systemDefault())
            formatter.format(instant)
        } catch (_: Exception) {
            iso
        }
    }
}
