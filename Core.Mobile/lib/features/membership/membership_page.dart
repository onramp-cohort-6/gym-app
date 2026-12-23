import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/features/membership/membership_providers.dart';
import 'package:gymhive/features/membership/sections/dues_card.dart';
import 'package:gymhive/features/membership/sections/plan_card.dart';
import 'package:gymhive/features/membership/sections/receipts_card.dart';
import 'package:gymhive/infrastructure/api/membership_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 55: the member's plan, dues and receipts. Read-only: paying and
/// renewing happen at the front desk.
class MembershipPage extends ConsumerWidget {
  const MembershipPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final appBar = AppTopBar(title: l10n.screenMembership);
    if (!ref.watch(featureSwitchesProvider).isEnabled(FeatureKeys.accounting)) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }
    return Scaffold(
      appBar: appBar,
      body: switch (ref.watch(myMembershipProvider)) {
        AsyncData(:final value) => RefreshIndicator(
          onRefresh: () => ref.refresh(myMembershipProvider.future),
          child: ListView(
            padding: EdgeInsetsDirectional.fromSTEB(
              AppSpacing.page,
              AppSpacing.sm,
              AppSpacing.page,
              AppSpacing.page + MediaQuery.paddingOf(context).bottom,
            ),
            children: [
              Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                spacing: AppSpacing.lg,
                children: [
                  PlanCard(subscription: value.currentSubscription),
                  DuesCard(dues: value.openDues),
                  AppBanner(message: l10n.membershipFrontDesk),
                  ReceiptsCard(receipts: value.recentReceipts),
                ],
              ),
            ],
          ),
        ),
        AsyncError(:final error) => _failure(
          error,
          () => ref.invalidate(myMembershipProvider),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }

  static Widget _failure(Object error, VoidCallback onRetry) {
    if (error is ApiException) {
      if (error.isNotBuilt) return const AppStateView.comingSoon();
      if (error.kind == ApiFailureKind.network) {
        return AppStateView.offline(onRetry: onRetry);
      }
      if (error.status == 403) return const AppStateView.permissionDenied();
    }
    return AppStateView.error(onRetry: onRetry);
  }
}
