import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Stands in for a tab whose feature is not built yet.
/// Delete it when the last tab has a real page.
class PlaceholderPage extends ConsumerWidget {
  const PlaceholderPage({required this.title, super.key});

  final String title;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final isArabic = Localizations.localeOf(context).languageCode == 'ar';
    return Scaffold(
      appBar: AppTopBar(
        title: title,
        actions: [
          if (kDebugMode)
            AppIconButton(
              icon: Symbols.widgets,
              label: l10n.openGallery,
              onPressed: () => context.push(AppRoutes.gallery),
            ),
          AppIconButton(
            icon: Symbols.translate,
            label: l10n.switchLanguage,
            onPressed: () => ref
                .read(localeProvider.notifier)
                .select(Locale(isArabic ? 'en' : 'ar')),
          ),
        ],
      ),
      body: AppStateView.empty(
        icon: Symbols.construction,
        title: l10n.placeholderTitle,
        message: l10n.placeholderMessage(title),
      ),
    );
  }
}
