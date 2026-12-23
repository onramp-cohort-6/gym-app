import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/partners/member_profile_providers.dart';
import 'package:gymhive/features/partners/sections/member_profile_details.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// What another member shows: public fields, level and badges (design 30).
class MemberProfilePage extends ConsumerWidget {
  const MemberProfilePage({required this.userId, super.key});

  final String userId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final switches = ref.watch(featureSwitchesProvider);
    final provider = memberProfileProvider(userId);
    final profile = ref.watch(provider);
    void retry() => ref.invalidate(provider);

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenMemberProfile),
      body: SafeArea(
        top: false,
        child: switch (profile) {
          AsyncData(:final value) => MemberProfileDetails(
            profile: value,
            onTrainTogether:
                !value.isPartner &&
                    value.lookingForPartner &&
                    switches.isEnabled(FeatureKeys.trainTogether)
                ? () => context.push(
                    AppRoutes.trainTogether(value.userId),
                    extra: value.displayName,
                  )
                : null,
            onMessage:
                value.conversationId != null &&
                    switches.isEnabled(FeatureKeys.chat)
                ? () =>
                      context.push(AppRoutes.directChat(value.conversationId!))
                : null,
          ),
          AsyncError(:final error)
              when error is ApiException && error.isNotBuilt =>
            const AppStateView.comingSoon(),
          AsyncError(:final error)
              when error is ApiException && error.code == 'Member.NotFound' =>
            AppStateView.empty(
              icon: Symbols.person_off,
              title: l10n.memberNotFoundTitle,
              message: l10n.memberNotFoundMessage,
            ),
          AsyncError(:final error)
              when error is ApiException &&
                  error.kind == ApiFailureKind.network =>
            AppStateView.offline(onRetry: retry),
          AsyncError() => AppStateView.error(onRetry: retry),
          _ => ListView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            children: const [AppSkeletonCard()],
          ),
        },
      ),
    );
  }
}
