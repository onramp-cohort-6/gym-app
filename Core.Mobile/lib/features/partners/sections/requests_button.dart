import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/partners/partners_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Opens the partner requests, with how many wait for an answer (design 29).
class RequestsButton extends ConsumerWidget {
  const RequestsButton({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final waiting = ref.watch(waitingRequestsProvider).value ?? 0;
    return TextButton(
      onPressed: () => context.push(AppRoutes.partnerRequests),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        spacing: AppSpacing.xs,
        children: [
          Text(l10n.partnersRequests),
          if (waiting > 0) Badge(label: Text('$waiting')),
        ],
      ),
    );
  }
}
