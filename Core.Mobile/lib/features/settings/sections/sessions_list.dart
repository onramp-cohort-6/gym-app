import 'package:gymhive/features/settings/settings_models.dart';
import 'package:gymhive/features/settings/settings_validators.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

String deviceName(AppLocalizations l10n, String? userAgent) =>
    switch (deviceKindOf(userAgent)) {
      DeviceKind.android => l10n.deviceAndroid,
      DeviceKind.ios => l10n.deviceIos,
      DeviceKind.windows => l10n.deviceWindows,
      DeviceKind.mac => l10n.deviceMac,
      DeviceKind.linux => l10n.deviceLinux,
      DeviceKind.unknown => l10n.deviceUnknown,
    };

/// The devices signed in to the account. The current one cannot be revoked
/// here: the member signs out instead.
class SessionsList extends StatelessWidget {
  const SessionsList({
    required this.sessions,
    required this.onRevoke,
    super.key,
  });

  final List<SessionInfo> sessions;
  final ValueChanged<SessionInfo> onRevoke;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final format = DateFormat.yMMMd(language).add_jm();
    return Column(
      children: [
        for (final session in sessions)
          AppListTile(
            title: deviceName(l10n, session.userAgent),
            subtitle: session.isCurrent
                ? l10n.sessionThisDevice
                : l10n.sessionSignedIn(format.format(session.createdAt)),
            leading: Icon(
              deviceKindOf(session.userAgent) == DeviceKind.android ||
                      deviceKindOf(session.userAgent) == DeviceKind.ios
                  ? Symbols.smartphone
                  : Symbols.computer,
              color: AppColors.onSurfaceVariant,
            ),
            trailing: session.isCurrent
                ? AppStatusBadge(
                    label: l10n.sessionActiveNow,
                    status: AppStatus.success,
                  )
                : Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      if (session.isSuspicious)
                        Padding(
                          padding: const EdgeInsetsDirectional.only(
                            end: AppSpacing.sm,
                          ),
                          child: AppStatusBadge(
                            label: l10n.sessionUnusual,
                            status: AppStatus.warning,
                          ),
                        ),
                      AppButton(
                        label: l10n.sessionRevoke,
                        variant: AppButtonVariant.secondary,
                        expand: false,
                        onPressed: () => onRevoke(session),
                      ),
                    ],
                  ),
          ),
      ],
    );
  }
}
