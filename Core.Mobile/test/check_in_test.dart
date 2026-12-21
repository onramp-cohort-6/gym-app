import 'dart:math';

import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/check_in/check_in_messages.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_repository.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';

/// Check-in data: refusal codes, their messages and the sample data source.
void main() {
  group('CheckInRefusal', () {
    test('maps the four API error codes', () {
      expect(
        CheckInRefusal.fromErrorCode('CheckIn.LocationDenied'),
        CheckInRefusal.locationDenied,
      );
      expect(
        CheckInRefusal.fromErrorCode('CheckIn.TooFar'),
        CheckInRefusal.tooFar,
      );
      expect(
        CheckInRefusal.fromErrorCode('CheckIn.QrInvalid'),
        CheckInRefusal.qrInvalid,
      );
      expect(
        CheckInRefusal.fromErrorCode('CheckIn.AlreadyToday'),
        CheckInRefusal.alreadyToday,
      );
    });

    test('returns null for any other code', () {
      expect(CheckInRefusal.fromErrorCode('CheckIn.BadQr'), isNull);
      expect(CheckInRefusal.fromErrorCode('Validation.Failed'), isNull);
    });
  });

  group('refusalMessage', () {
    for (final locale in AppLocalizations.supportedLocales) {
      test('has a text and a next step for every refusal in '
          '${locale.languageCode}', () async {
        final l10n = await AppLocalizations.delegate.load(locale);
        for (final refusal in CheckInRefusal.values) {
          final text = refusalMessage(l10n, refusal);
          expect(text.title, isNotEmpty);
          expect(text.message, isNotEmpty);
          expect(text.actionLabel, isNotEmpty);
        }
      });
    }

    test('location denied leads to the settings, not a new scan', () async {
      final l10n = await AppLocalizations.delegate.load(const Locale('en'));
      expect(
        refusalMessage(l10n, CheckInRefusal.locationDenied).nextStep,
        RefusalNextStep.openLocationSettings,
      );
      expect(
        refusalMessage(l10n, CheckInRefusal.tooFar).nextStep,
        RefusalNextStep.scanAgain,
      );
    });

    test('already today shows the time when it is known', () async {
      final l10n = await AppLocalizations.delegate.load(const Locale('en'));
      final text = refusalMessage(
        l10n,
        CheckInRefusal.alreadyToday,
        checkedInAtTime: '07:42',
      );
      expect(text.message, contains('07:42'));
      expect(text.nextStep, RefusalNextStep.goHome);
    });
  });

  group('SampleCheckInRepository', () {
    const atGym = (
      SampleCheckInRepository.gymLatitude,
      SampleCheckInRepository.gymLongitude,
    );
    late SampleCheckInRepository repository;

    setUp(() => repository = SampleCheckInRepository(latency: Duration.zero));

    Future<CheckInOutcome> scan({
      String qr = SampleCheckInRepository.qrToken,
      (double, double)? at = atGym,
      String? key,
    }) => repository.checkIn(
      qrToken: qr,
      latitude: at?.$1,
      longitude: at?.$2,
      idempotencyKey: key ?? newIdempotencyKey(),
    );

    CheckInRefusal? refusalOf(CheckInOutcome outcome) =>
        outcome is CheckInRefused ? outcome.refusal : null;

    test('is marked as sample data', () {
      expect(repository.usesSampleData, isTrue);
    });

    test('refuses a scan without a location and gives no points', () async {
      expect(refusalOf(await scan(at: null)), CheckInRefusal.locationDenied);
      expect((await repository.getStatus()).checkedInToday, isFalse);
    });

    test('refuses an unknown QR code', () async {
      expect(refusalOf(await scan(qr: 'other')), CheckInRefusal.qrInvalid);
    });

    test('refuses a scan outside the radius', () async {
      // About 1 km north of the sample gym.
      final far = (SampleCheckInRepository.gymLatitude + 0.01, atGym.$2);
      expect(refusalOf(await scan(at: far)), CheckInRefusal.tooFar);
    });

    test('accepts one check-in a day, then refuses the next', () async {
      final first = await scan();
      expect(first, isA<CheckInAccepted>());
      final result = (first as CheckInAccepted).result;
      expect(result.pointsEarned, greaterThan(0));
      expect(result.breakdown, isNotEmpty);

      final status = await repository.getStatus();
      expect(status.checkedInToday, isTrue);
      expect(status.checkedInAt, result.checkedInAt);

      expect(refusalOf(await scan()), CheckInRefusal.alreadyToday);
    });

    test('a repeat with the same key returns the first result', () async {
      final first = await scan(key: 'same-key');
      final repeat = await scan(key: 'same-key');
      expect(identical(first, repeat), isTrue);
    });
  });

  test('newIdempotencyKey makes a version 4 UUID', () {
    final key = newIdempotencyKey(Random(1));
    expect(
      key,
      matches(
        RegExp(
          r'^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-'
          r'[0-9a-f]{12}$',
        ),
      ),
    );
    expect(newIdempotencyKey(), isNot(newIdempotencyKey()));
  });
}
