import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:gymhive/kit/widgets/app_status_badge.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Shows a short message at the bottom, replacing the current one.
void showAppSnackBar(
  BuildContext context,
  String message, {
  AppStatus status = AppStatus.neutral,
}) {
  final icon = switch (status) {
    AppStatus.neutral => null,
    AppStatus.accent => (Symbols.info, AppColors.onPrimaryTint),
    AppStatus.success => (Symbols.check_circle, AppColors.successForeground),
    AppStatus.warning => (Symbols.warning, AppColors.warningForeground),
    AppStatus.error => (Symbols.error, AppColors.errorForeground),
  };
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(
      SnackBar(
        content: Row(
          spacing: AppSpacing.md,
          children: [
            if (icon case (final data, final color)) Icon(data, color: color),
            Expanded(child: Text(message)),
          ],
        ),
      ),
    );
}
