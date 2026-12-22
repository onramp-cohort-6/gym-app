import 'dart:async';

import 'package:geolocator/geolocator.dart';

/// Where the member is, asked once for each scan. The server decides if that
/// is close enough to the gym.
sealed class MemberLocation {
  const MemberLocation();
}

class LocationFound extends MemberLocation {
  const LocationFound(this.latitude, this.longitude);

  final double latitude;
  final double longitude;
}

/// Location is off, or the app may not use the precise location. The scan is
/// sent without coordinates, and the server refuses it.
class LocationDenied extends MemberLocation {
  const LocationDenied();
}

/// Location is allowed, but the phone found no position in time. The scan is
/// not sent: the member did nothing wrong and can try again.
class LocationNotFound extends MemberLocation {
  const LocationNotFound();
}

/// The phone's location. Replaced by a fake in tests.
abstract interface class LocationSource {
  /// Asks for permission the first time.
  Future<MemberLocation> locate();

  /// Opens the settings page that can fix a [LocationDenied].
  Future<void> openLocationSettings();

  /// Opens this app's own settings page, for the camera permission.
  Future<void> openAppSettings();
}

class DeviceLocationSource implements LocationSource {
  const DeviceLocationSource();

  static const _timeLimit = Duration(seconds: 15);

  @override
  Future<MemberLocation> locate() async {
    if (!await Geolocator.isLocationServiceEnabled()) {
      return const LocationDenied();
    }
    var permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
    }
    if (permission != LocationPermission.whileInUse &&
        permission != LocationPermission.always) {
      return const LocationDenied();
    }
    // An approximate position can be kilometres off: useless for a radius of
    // about 150 m, and "too far" would mislead a member who is at the gym.
    if (await Geolocator.getLocationAccuracy() ==
        LocationAccuracyStatus.reduced) {
      return const LocationDenied();
    }
    try {
      final position = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(
          accuracy: LocationAccuracy.high,
          timeLimit: _timeLimit,
        ),
      );
      return LocationFound(position.latitude, position.longitude);
    } on TimeoutException {
      return const LocationNotFound();
    } on LocationServiceDisabledException {
      return const LocationDenied();
    } on PermissionDeniedException {
      return const LocationDenied();
    }
  }

  @override
  Future<void> openLocationSettings() async {
    if (await Geolocator.isLocationServiceEnabled()) {
      await Geolocator.openAppSettings();
    } else {
      await Geolocator.openLocationSettings();
    }
  }

  @override
  Future<void> openAppSettings() => Geolocator.openAppSettings();
}
