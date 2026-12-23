package com.vu.smartattendance

import android.Manifest
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import android.os.Bundle
import android.text.InputType
import android.view.View
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AppCompatActivity
import androidx.core.content.ContextCompat
import androidx.lifecycle.lifecycleScope
import com.vu.smartattendance.databinding.ActivityLoginBinding
import kotlinx.coroutines.launch
import org.json.JSONObject

class LoginActivity : AppCompatActivity() {
    private lateinit var binding: ActivityLoginBinding
    private lateinit var session: SessionManager
    private var isPasswordVisible = false

    private val permLauncher = registerForActivityResult(
        ActivityResultContracts.RequestMultiplePermissions()
    ) { }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        binding = ActivityLoginBinding.inflate(layoutInflater)
        setContentView(binding.root)

        session = SessionManager(this)
        requestAppPermissions()

        if (session.getToken().isNotEmpty() && session.getAttendanceId() > 0) {
            startActivity(Intent(this, HomeActivity::class.java))
            finish()
            return
        }

        binding.btnTogglePassword.setOnClickListener {
            isPasswordVisible = !isPasswordVisible
            binding.etPassword.inputType = if (isPasswordVisible)
                InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_VISIBLE_PASSWORD
            else
                InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_PASSWORD
            binding.etPassword.setSelection(binding.etPassword.text.length)
        }

        binding.btnLogin.setOnClickListener {
            val empId = binding.etEmployeeId.text.toString().trim()
            val pass = binding.etPassword.text.toString()
            if (empId.isEmpty() || pass.isEmpty()) {
                showError("Please enter Employee ID and password.")
                return@setOnClickListener
            }
            doLogin(empId, pass)
        }
    }

    private fun doLogin(empId: String, pass: String) {
        binding.btnLogin.isEnabled = false
        binding.tvError.visibility = View.GONE

        lifecycleScope.launch {
            try {
                val res = ApiService.create().employeeLogin(EmployeeLoginReq(empId, pass))
                if (res.isSuccessful && res.body() != null) {
                    val data = res.body()!!
                    session.saveAuth(data.token, data.employeeId, data.name)

                    if (data.openAttendanceId != null) {
                        session.setAttendanceSession(data.openAttendanceId, data.openLoginTime ?: "")
                        TrackingService.start(this@LoginActivity)
                        startActivity(Intent(this@LoginActivity, HomeActivity::class.java))
                    } else {
                        val intent = Intent(this@LoginActivity, CaptureActivity::class.java)
                        intent.putExtra("MODE", "LOGIN")
                        startActivity(intent)
                    }
                    finish()
                } else {
                    val errBody = res.errorBody()?.string() ?: ""
                    val msg = try {
                        JSONObject(errBody).optString("message", "Login failed.")
                    } catch (_: Exception) { "Login failed (${res.code()})." }
                    showError(msg)
                }
            } catch (e: Exception) {
                showError("Cannot connect to server. Check Wi-Fi/USB and API (${e.localizedMessage}).")
            } finally {
                binding.btnLogin.isEnabled = true
            }
        }
    }

    private fun showError(msg: String) {
        binding.tvError.text = msg
        binding.tvError.visibility = View.VISIBLE
    }

    private fun requestAppPermissions() {
        val perms = mutableListOf(
            Manifest.permission.CAMERA,
            Manifest.permission.ACCESS_FINE_LOCATION,
            Manifest.permission.ACCESS_COARSE_LOCATION
        )
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            perms.add(Manifest.permission.POST_NOTIFICATIONS)
        }
        val missing = perms.filter {
            ContextCompat.checkSelfPermission(this, it) != PackageManager.PERMISSION_GRANTED
        }
        if (missing.isNotEmpty()) permLauncher.launch(missing.toTypedArray())
    }
}
