import Flutter
import Security
import UIKit

@main
@objc class AppDelegate: FlutterAppDelegate, FlutterImplicitEngineDelegate {
  override func application(
    _ application: UIApplication,
    didFinishLaunchingWithOptions launchOptions: [UIApplication.LaunchOptionsKey: Any]?
  ) -> Bool {
    clearKeychainOnFirstRun(application)
    return super.application(application, didFinishLaunchingWithOptions: launchOptions)
  }

  /// The Keychain survives an uninstall, UserDefaults does not. On the first run of a fresh install, remove what an
  /// earlier install left there (the refresh token is the only secret the app keeps), so a reinstall starts signed out.
  private func clearKeychainOnFirstRun(_ application: UIApplication) {
    let installed = "installed"
    // Before the first unlock neither store can be read: try again on a later run.
    guard application.isProtectedDataAvailable,
      !UserDefaults.standard.bool(forKey: installed)
    else { return }
    SecItemDelete([kSecClass as String: kSecClassGenericPassword] as CFDictionary)
    UserDefaults.standard.set(true, forKey: installed)
  }

  func didInitializeImplicitFlutterEngine(_ engineBridge: FlutterImplicitEngineBridge) {
    GeneratedPluginRegistrant.register(with: engineBridge.pluginRegistry)
  }
}
