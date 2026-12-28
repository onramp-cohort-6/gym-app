import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

/// Import rules for the API layer (S0.3): features read only the API files in `lib/infrastructure/api/`, and
/// only that folder talks HTTP.
void main() {
  List<(String, int, String)> imports(String folder) => [
    for (final file in Directory(folder).listSync(recursive: true))
      if (file is File && file.path.endsWith('.dart'))
        for (final (index, line) in file.readAsLinesSync().indexed)
          if (line.startsWith('import ') || line.startsWith('export '))
            (file.path, index + 1, line),
  ];

  test('features never import Dio, the API core or the generated client', () {
    final found = imports('lib/features');
    expect(
      found,
      isNotEmpty,
      reason: 'lib/features should have imports to check',
    );

    final offenders = [
      for (final (path, line, text) in found)
        if (text.contains('package:dio/') ||
            text.contains('infrastructure/api/core/') ||
            text.contains('infrastructure/api/generated/'))
          '$path:$line $text',
    ];

    expect(offenders, isEmpty);
  });

  test('only lib/infrastructure/api imports Dio or the generated client', () {
    final offenders = [
      for (final folder in [
        'lib/app',
        'lib/features',
        'lib/kit',
        'lib/gallery',
      ])
        for (final (path, line, text) in imports(folder))
          if (text.contains('package:dio/') ||
              text.contains('infrastructure/api/generated/'))
            '$path:$line $text',
    ];

    expect(offenders, isEmpty);
  });

  test('the app never uses a fake repository (tests only)', () {
    final offenders = [
      for (final file in Directory('lib').listSync(recursive: true))
        if (file is File &&
            file.path.endsWith('.dart') &&
            const [
              'FakeAuthRepository',
              'FakeJoinGymRepository',
              'FakeSessionsRepository',
              'FakeBookingsRepository',
              'FakeServiceCatalogRepository',
              'FakeServicesRepository',
              'FakeInviteRepository',
            ].any(file.readAsStringSync().contains))
          file.path,
    ];

    expect(offenders, isEmpty);
  });

  test('the app never uses the fake settings repository (tests only)', () {
    final offenders = [
      for (final file in Directory('lib').listSync(recursive: true))
        if (file is File &&
            file.path.endsWith('.dart') &&
            file.readAsStringSync().contains('FakeSettingsRepository'))
          file.path,
    ];

    expect(offenders, isEmpty);
  });

  test('a release build cannot reach a fake or sample repository', () {
    // Repositories that an open PR connects to the API. Each PR removes its
    // own name from this list.
    const connectedByOpenPr = {
      'FakeJoinGymRepository',
      'FakeProfileRepository',
      'FakeChatsRepository',
      'FakeChannelRepository',
      'FakeInviteRepository',
      'FakeLeaveGymRepository',
      'FakeGymSwitcherRepository',
      'FakeServicesRepository',
    };
    final use = RegExp(r'\b((?:Fake|Sample)[A-Za-z]*Repository)\(');
    final offenders = <String>[];
    for (final file in Directory('lib').listSync(recursive: true)) {
      if (file is! File || !file.path.endsWith('.dart')) continue;
      final text = file.readAsStringSync();
      for (final match in use.allMatches(text)) {
        final name = match.group(1)!;
        // The file that declares the class is not a use of it.
        if (text.contains('class $name') || connectedByOpenPr.contains(name)) {
          continue;
        }
        // Every other use must be behind kDebugMode (directly or through a
        // provider that reads it), so a release build shows coming soon.
        if (!text.contains('kDebugMode')) {
          offenders.add('${file.path}: $name');
        }
      }
    }

    expect(offenders, isEmpty);
  });
}
