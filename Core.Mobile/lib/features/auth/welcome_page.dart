import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// First screen for a signed-out member: pick a language, then sign in or
/// create an account.
class WelcomePage extends ConsumerWidget {
  const WelcomePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final isArabic = Localizations.localeOf(context).languageCode == 'ar';
    void select(String code) =>
        ref.read(localeProvider.notifier).select(Locale(code));

    return Scaffold(
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const SizedBox(height: AppSpacing.xl),
              Text(
                'GYMHIVE',
                textAlign: TextAlign.center,
                style: textTheme.displaySmall!.copyWith(
                  color: AppColors.accent,
                ),
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(
                l10n.authTagline,
                textAlign: TextAlign.center,
                style: textTheme.headlineMedium,
              ),
              const SizedBox(height: AppSpacing.md),
              Text(
                l10n.welcomeSubtitle,
                textAlign: TextAlign.center,
                style: textTheme.bodyMedium,
              ),
              const SizedBox(height: AppSpacing.xl),
              Text(l10n.authSelectLanguage, style: textTheme.titleMedium),
              const SizedBox(height: AppSpacing.sm),
              AppCard(
                padding: EdgeInsetsDirectional.zero,
                child: Column(
                  children: [
                    _LanguageRow(
                      label: l10n.languageEnglish,
                      isSelected: !isArabic,
                      onTap: () => select('en'),
                    ),
                    const Divider(height: 1, color: AppColors.border),
                    _LanguageRow(
                      label: l10n.languageArabic,
                      isSelected: isArabic,
                      onTap: () => select('ar'),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: AppSpacing.xl),
              AppButton(
                label: l10n.authCreateAccount,
                onPressed: () => context.push(AppRoutes.signUp),
              ),
              const SizedBox(height: AppSpacing.sm),
              AppButton(
                label: l10n.authSignIn,
                variant: AppButtonVariant.secondary,
                onPressed: () => context.push(AppRoutes.signIn),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _LanguageRow extends StatelessWidget {
  const _LanguageRow({
    required this.label,
    required this.isSelected,
    required this.onTap,
  });

  final String label;
  final bool isSelected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      selected: isSelected,
      child: AppListTile(
        title: label,
        trailing: Icon(
          isSelected ? Symbols.check_circle : Symbols.radio_button_unchecked,
          color: isSelected ? AppColors.accent : AppColors.onSurfaceVariant,
        ),
        onTap: onTap,
      ),
    );
  }
}
