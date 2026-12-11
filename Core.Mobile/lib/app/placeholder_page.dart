import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Stands in for a tab whose feature is not built yet.
/// Delete it when the last tab has a real page.
class PlaceholderPage extends ConsumerWidget {
  const PlaceholderPage({required this.title, super.key});

  final String title;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final isArabic = Localizations.localeOf(context).languageCode == 'ar';
    return Scaffold(
      appBar: AppBar(
        title: Text(title),
        actions: [
          IconButton(
            icon: const Icon(Icons.translate),
            tooltip: l10n.switchLanguage,
            onPressed: () => ref
                .read(localeProvider.notifier)
                .select(Locale(isArabic ? 'en' : 'ar')),
          ),
        ],
      ),
      body: Center(
        child: Padding(
          padding: const EdgeInsetsDirectional.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.construction, size: 48),
              const SizedBox(height: 16),
              Text(l10n.placeholderTitle, style: textTheme.titleLarge),
              const SizedBox(height: 8),
              Text(l10n.placeholderMessage(title), textAlign: TextAlign.center),
            ],
          ),
        ),
      ),
    );
  }
}
