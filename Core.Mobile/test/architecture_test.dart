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
              'FakeGymSwitcherRepository',
              'FakeChannelRepository',
              'FakeChatsRepository',
              'FakeProfileRepository',
              'FakeJoinGymRepository',
              'FakeSessionsRepository',
              'FakeBookingsRepository',
              'FakeServiceCatalogRepository',
              'FakeServicesRepository',
              'FakeInviteRepository',
              'FakeJoinRequestRepository',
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
    const connectedByOpenPr = <String>{};
    final use = RegExp(r'\b((?:Fake|Sample)[A-Za-z]*Repository)\(');
    final used = <String>{};
    final offenders = <String>[];
    for (final file in Directory('lib').listSync(recursive: true)) {
      if (file is! File || !file.path.endsWith('.dart')) continue;
      final text = file.readAsStringSync().replaceAll(RegExp(r'//.*'), '');
      // One entry for each top-level declaration.
      final declarations = text.split(RegExp(r'\n(?=[A-Za-z@])'));
      // The names of the providers in this file that read kDebugMode.
      final debugOnly = [
        for (final declaration in declarations)
          if (declaration.contains('kDebugMode'))
            ?RegExp(r'^final (\w+)').firstMatch(declaration)?.group(1),
      ];
      for (final declaration in declarations) {
        for (final match in use.allMatches(declaration)) {
          final name = match.group(1)!;
          // The file that declares the class is not a use of it.
          if (text.contains('class $name')) continue;
          used.add(name);
          // Every other use must be behind kDebugMode, in its own provider
          // or through one it watches, so a release build shows coming soon.
          final guarded =
              declaration.contains('kDebugMode') ||
              debugOnly.any((p) => declaration.contains('ref.watch($p)'));
          if (!guarded && !connectedByOpenPr.contains(name)) {
            offenders.add('${file.path}: $name');
          }
        }
      }
    }

    expect(offenders, isEmpty);
    expect(
      connectedByOpenPr.difference(used),
      isEmpty,
      reason: 'the app no longer uses these, so take them off the list',
    );
  });
}
