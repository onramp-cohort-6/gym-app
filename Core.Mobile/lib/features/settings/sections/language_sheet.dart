import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Each language is written in itself, so it can always be found.
const languageNameEn = 'English';
const languageNameAr = 'العربية';

/// Lets the member pick the app language. The whole app changes at once.
Future<void> showLanguageSheet(BuildContext context, WidgetRef ref) {
  final l10n = AppLocalizations.of(context);
  final current = Localizations.localeOf(context).languageCode;
  return showAppSheet<void>(
    context,
    title: l10n.settingsLanguage,
    builder: (sheetContext) => Column(
      children: [
        for (final (code, name) in [
          ('en', languageNameEn),
          ('ar', languageNameAr),
        ])
          AppListTile(
            title: name,
            trailing: code == current
                ? const Icon(Symbols.check_circle, color: AppColors.accent)
                : null,
            onTap: () {
              ref.read(localeProvider.notifier).select(Locale(code));
              Navigator.of(sheetContext).pop();
            },
          ),
      ],
    ),
  );
}
