import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The four preference switches and the Save button.
class PreferencesForm extends StatefulWidget {
  const PreferencesForm({
    required this.initial,
    required this.isSaving,
    required this.onSave,
    super.key,
  });

  final Preferences initial;
  final bool isSaving;
  final ValueChanged<Preferences> onSave;

  @override
  State<PreferencesForm> createState() => _PreferencesFormState();
}

class _PreferencesFormState extends State<PreferencesForm> {
  late bool _leaderboard = widget.initial.showOnLeaderboard;
  late bool _partner = widget.initial.lookingForPartner;
  late bool _push = widget.initial.pushEnabled;
  late bool _inApp = widget.initial.inAppEnabled;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    Widget row(
      String title,
      String subtitle,
      bool value,
      ValueChanged<bool> on,
    ) => SwitchListTile(
      contentPadding: EdgeInsetsDirectional.zero,
      title: Text(title),
      subtitle: Text(subtitle),
      value: value,
      onChanged: widget.isSaving ? null : on,
    );
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        row(
          l10n.prefLeaderboard,
          l10n.prefLeaderboardHelper,
          _leaderboard,
          (v) => setState(() => _leaderboard = v),
        ),
        row(
          l10n.prefLookingForPartner,
          l10n.prefLookingForPartnerHelper,
          _partner,
          (v) => setState(() => _partner = v),
        ),
        const SizedBox(height: AppSpacing.md),
        Text(l10n.prefNotifications, style: textTheme.titleSmall),
        row(
          l10n.prefPush,
          l10n.prefPushHelper,
          _push,
          (v) => setState(() => _push = v),
        ),
        row(
          l10n.prefInApp,
          l10n.prefInAppHelper,
          _inApp,
          (v) => setState(() => _inApp = v),
        ),
        const SizedBox(height: AppSpacing.lg),
        AppButton(
          label: l10n.preferencesSave,
          isLoading: widget.isSaving,
          onPressed: () => widget.onSave(
            Preferences(
              lookingForPartner: _partner,
              showOnLeaderboard: _leaderboard,
              pushEnabled: _push,
              inAppEnabled: _inApp,
            ),
          ),
        ),
      ],
    );
  }
}
