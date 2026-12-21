import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/features/partners/partners_providers.dart';
import 'package:gymhive/features/partners/sections/train_together_form.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

/// Asks a member to train together (design 31).
class TrainTogetherSheet extends ConsumerWidget {
  const TrainTogetherSheet({required this.userId, this.memberName, super.key});

  final String userId;
  final String? memberName;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.trainTogether);
    final state = ref.watch(sendRequestProvider(userId));

    Future<void> send(DateTime? suggestedTime, String? message) async {
      final created = await ref
          .read(sendRequestProvider(userId).notifier)
          .send(suggestedTime: suggestedTime, message: message);
      if (created == null || !context.mounted) return;
      final language = Localizations.localeOf(context).languageCode;
      showAppSnackBar(
        context,
        l10n.partnersSentMessage(
          westernDigits(DateFormat.MMMd(language))
              .format(created.expiresAtUtc.toLocal()),
        ),
        status: AppStatus.success,
      );
      await Navigator.of(context).maybePop();
    }

    return SafeArea(
      top: false,
      child: SingleChildScrollView(
        padding: EdgeInsetsDirectional.only(
          start: AppSpacing.page,
          end: AppSpacing.page,
          top: AppSpacing.lg,
          bottom: AppSpacing.lg + MediaQuery.viewInsetsOf(context).bottom,
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          spacing: AppSpacing.lg,
          children: [
            Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.xs,
              children: [
                Semantics(
                  header: true,
                  child: Text(
                    l10n.screenTrainTogether,
                    style: textTheme.titleLarge,
                  ),
                ),
                if (memberName case final name?)
                  Text(
                    l10n.partnersRequestTo(name),
                    style: textTheme.bodySmall!.copyWith(
                      color: AppColors.onSurfaceVariant,
                    ),
                  ),
              ],
            ),
            if (isOn)
              TrainTogetherForm(
                isSending: state.isSending,
                failure: state.failure,
                onSend: send,
                onCancel: () => Navigator.of(context).maybePop(),
              )
            else
              const AppStateView.comingSoon(),
          ],
        ),
      ),
    );
  }
}
