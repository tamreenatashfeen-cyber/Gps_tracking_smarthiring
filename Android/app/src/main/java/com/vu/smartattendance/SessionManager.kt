package com.vu.smartattendance

import android.content.Context
import java.util.Locale

class SessionManager(context: Context) {
    private val prefs = context.getSharedPreferences("smart_attendance_prefs", Context.MODE_PRIVATE)

    fun saveAuth(token: String, empId: String, name: String) {
        prefs.edit()
            .putString("token", token)
            .putString("empId", empId)
            .putString("name", name)
            .apply()
    }

    fun setAttendanceSession(attendanceId: Int, loginTime: String) {
        prefs.edit()
            .putInt("attendanceId", attendanceId)
            .putString("loginTime", loginTime)
            .apply()
    }

    fun updateLastLocation(lat: Double?, lng: Double?, status: String) {
        val text = if (status == "ON" && lat != null && lng != null)
            String.format(Locale.US, "Lat: %.4f°  |  Lng: %.4f°", lat, lng)
        else
            "GPS OFF — Enable Location"
        prefs.edit().putString("lastLocation", text).apply()
    }

    fun getToken(): String = prefs.getString("token", "") ?: ""
    fun getEmpId(): String = prefs.getString("empId", "") ?: ""
    fun getName(): String = prefs.getString("name", "") ?: ""
    fun getAttendanceId(): Int = prefs.getInt("attendanceId", -1)
    fun getLoginTime(): String = prefs.getString("loginTime", "--") ?: "--"
    fun getLastLocation(): String = prefs.getString("lastLocation", "Waiting for GPS...") ?: "Waiting for GPS..."

    fun clearSession() {
        prefs.edit().clear().apply()
    }
}
