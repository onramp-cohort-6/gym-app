import java.util.Base64
import java.util.Properties

plugins {
    id("com.android.application")
    // The Flutter Gradle Plugin must be applied after the Android and Kotlin Gradle plugins.
    id("dev.flutter.flutter-gradle-plugin")
}

// The release key is never in the repository. It is read from a properties file (storeFile, storePassword, keyAlias,
// keyPassword) that GYMHIVE_SIGNING_PROPERTIES names, or ~/secrets/gymhive/key.properties. Without that file the
// release APK is left unsigned: it is never signed with the debug key.
val signingFile = File(
    System.getenv("GYMHIVE_SIGNING_PROPERTIES")
        ?: "${System.getProperty("user.home")}/secrets/gymhive/key.properties",
)
val signing = Properties().apply { if (signingFile.isFile) signingFile.inputStream().use(::load) }

// A build made for the stage server (--dart-define=APP_ENV=stage) says so in its version name, so nobody installs
// it as the demo build. Flutter passes the dart-defines to Gradle as comma-separated Base64.
val isStageBuild = (project.findProperty("dart-defines") as String?)
    .orEmpty()
    .split(",")
    .filter { it.isNotEmpty() }
    .any { String(Base64.getDecoder().decode(it)) == "APP_ENV=stage" }

android {
    namespace = "com.gymhive.app"
    compileSdk = flutter.compileSdkVersion
    ndkVersion = flutter.ndkVersion

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    defaultConfig {
        applicationId = "com.gymhive.app"
        // You can update the following values to match your application needs.
        // For more information, see: https://flutter.dev/to/review-gradle-config.
        minSdk = flutter.minSdkVersion
        targetSdk = flutter.targetSdkVersion
        // Uses the version code from pubspec.yaml. When using split APKs, 1000 * ABI_VERSION
        // is added automatically by Flutter. (https://developer.android.com/studio/build/configure-apk-splits#configure-APK-versions)
        // You can force using the value of versionCode by specifying the `-P force-version-code-ignoring-abi=true`
        // flag during build.
        versionCode = flutter.versionCode
        versionName = flutter.versionName + if (isStageBuild) "-stage" else ""
    }

    signingConfigs {
        if (signingFile.isFile) {
            create("release") {
                // A relative storeFile is looked up next to the properties file.
                storeFile = signingFile.parentFile.resolve(signing.getProperty("storeFile"))
                storePassword = signing.getProperty("storePassword")
                keyAlias = signing.getProperty("keyAlias")
                keyPassword = signing.getProperty("keyPassword")
            }
        }
    }

    buildTypes {
        release {
            signingConfig = signingConfigs.findByName("release")
        }
    }
}

kotlin {
    compilerOptions {
        jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
    }
}

flutter {
    source = "../.."
}
