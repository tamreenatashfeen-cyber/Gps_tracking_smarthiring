package com.vu.smartattendance

import okhttp3.MultipartBody
import okhttp3.OkHttpClient
import okhttp3.RequestBody
import retrofit2.Response
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory
import retrofit2.http.*
import java.util.concurrent.TimeUnit

data class EmployeeLoginReq(val employeeId: String, val password: String)
data class EmployeeLoginRes(
    val token: String,
    val employeeId: String,
    val name: String,
    val openAttendanceId: Int?,
    val openLoginTime: String?
)
data class AttendanceRes(val attendanceId: Int, val loginTime: String?, val logoutTime: String?)
data class LocationDto(
    val attendanceId: Int,
    val latitude: Double?,
    val longitude: Double?,
    val recordedAt: String,
    val gpsStatus: String,
    val clientRecordId: String
)
data class LocationSyncRes(val inserted: Int, val syncedClientRecordIds: List<String>)

interface ApiService {
    @POST("api/auth/employee-login")
    suspend fun employeeLogin(@Body req: EmployeeLoginReq): Response<EmployeeLoginRes>

    @Multipart
    @POST("api/attendance/login")
    suspend fun markLogin(
        @Header("Authorization") auth: String,
        @Part photo: MultipartBody.Part,
        @Part("Latitude") lat: RequestBody,
        @Part("Longitude") lng: RequestBody,
        @Part("CapturedAt") capturedAt: RequestBody,
        @Part("ClientRecordId") clientRecordId: RequestBody
    ): Response<AttendanceRes>

    @Multipart
    @POST("api/attendance/logout")
    suspend fun markLogout(
        @Header("Authorization") auth: String,
        @Part photo: MultipartBody.Part,
        @Part("Latitude") lat: RequestBody,
        @Part("Longitude") lng: RequestBody,
        @Part("CapturedAt") capturedAt: RequestBody,
        @Part("ClientRecordId") clientRecordId: RequestBody
    ): Response<AttendanceRes>

    @POST("api/location")
    suspend fun postLocations(
        @Header("Authorization") auth: String,
        @Body items: List<LocationDto>
    ): Response<LocationSyncRes>

    companion object {
        private const val BASE_URL = "http://localhost:5197/"

        fun create(): ApiService {
            val client = OkHttpClient.Builder()
                .connectTimeout(20, TimeUnit.SECONDS)
                .readTimeout(20, TimeUnit.SECONDS)
                .build()

            return Retrofit.Builder()
                .baseUrl(BASE_URL)
                .client(client)
                .addConverterFactory(GsonConverterFactory.create())
                .build()
                .create(ApiService::class.java)
        }
    }
}
