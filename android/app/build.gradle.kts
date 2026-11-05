plugins { id("com.android.application") }
android {
    namespace = "com.example.nuwahello"
    compileSdk = 36
    defaultConfig {
        applicationId = "com.example.nuwasample.android"
        minSdk = 28
        targetSdk = 33
        versionCode = 5
        versionName = "4.1-i18n"
    }
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_11
        targetCompatibility = JavaVersion.VERSION_11
    }
}
dependencies {
    implementation(files("libs/NuwaSDK-2021-07-08_1058_2.1.0.08_e21fe7.aar"))
    implementation("androidx.appcompat:appcompat:1.7.0")
    implementation("com.google.code.gson:gson:2.8.2")
    implementation("com.squareup.okhttp3:okhttp:3.9.1")
    testImplementation("junit:junit:4.13.2")
}
