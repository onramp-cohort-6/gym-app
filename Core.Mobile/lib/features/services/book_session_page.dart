import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/sections/booking_confirmation.dart';
import 'package:gymhive/features/services/sections/session_tile.dart';
import 'package:gymhive/features/services/services_format.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart' show GymDate;
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Pick a coach, a day and a slot, add a note and send the booking request.
class BookSessionPage extends ConsumerStatefulWidget {
  const BookSessionPage({required this.serviceId, super.key});

  final String serviceId;

  @override
  ConsumerState<BookSessionPage> createState() => _BookSessionPageState();
}

class _BookSessionPageState extends ConsumerState<BookSessionPage> {
  final _note = TextEditingController();
  String? _coachId;
  GymDate? _day;
  String? _sessionId;

  @override
  void dispose() {
    _note.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final service = ref.watch(serviceProvider(widget.serviceId));
    final sessions = ref.watch(sessionsProvider(widget.serviceId));
    final book = ref.watch(bookSessionProvider);

    if (book.status == BookStatus.done) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenBookSession),
        body: SafeArea(
          top: false,
          child: BookingConfirmation(
            booking: book.result!,
            onViewBookings: () => context.go(AppRoutes.bookings),
            onDone: () => context.pop(),
          ),
        ),
      );
    }

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenBookSession),
      body: SafeArea(
        top: false,
        child: switch ((service, sessions)) {
          (AsyncData(value: final svc), AsyncData(value: final all)) => _form(
            context,
            svc,
            all,
            book,
          ),
          (AsyncError(), _) || (_, AsyncError()) => AppStateView.error(
            onRetry: () {
              ref.invalidate(serviceProvider(widget.serviceId));
              ref.invalidate(sessionsProvider(widget.serviceId));
            },
          ),
          _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
        },
      ),
    );
  }

  Widget _form(
    BuildContext context,
    Service service,
    List<ServiceSession> all,
    BookState book,
  ) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final byCoach = [
      for (final s in all)
        if (_coachId == null || s.coach?.id == _coachId) s,
    ];
    final days = {for (final s in byCoach) s.date}.toList()..sort();
    final day = days.contains(_day) ? _day : (days.isEmpty ? null : days.first);
    final slots = [
      for (final s in byCoach)
        if (day != null && s.date == day) s,
    ];
    final selected = slots.where((s) => s.id == _sessionId).firstOrNull;

    return ListView(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      children: [
        Text(service.name, style: textTheme.headlineSmall),
        Text(
          '${l10n.serviceMinutes(service.durationMinutes)} · ${priceText(context, service)}'
          '${service.price == null ? '' : ' · ${l10n.servicePayAtClub}'}',
          style: textTheme.bodyMedium,
        ),
        if (all.isEmpty) ...[
          const SizedBox(height: AppSpacing.xl),
          AppStateView.empty(isCompact: true, title: l10n.serviceNoSessions),
        ] else ...[
          if (service.coaches.length > 1) ...[
            const SizedBox(height: AppSpacing.lg),
            Text(l10n.bookSelectCoach, style: textTheme.titleSmall),
            const SizedBox(height: AppSpacing.sm),
            Wrap(
              spacing: AppSpacing.sm,
              children: [
                AppFilterChip(
                  label: l10n.bookAnyCoach,
                  isSelected: _coachId == null,
                  onSelected: (_) => setState(() {
                    _coachId = null;
                    _sessionId = null;
                  }),
                ),
                for (final c in service.coaches)
                  AppFilterChip(
                    label: c.name,
                    isSelected: _coachId == c.id,
                    onSelected: (_) => setState(() {
                      _coachId = c.id;
                      _sessionId = null;
                    }),
                  ),
              ],
            ),
          ],
          const SizedBox(height: AppSpacing.lg),
          Text(l10n.bookSelectDate, style: textTheme.titleSmall),
          const SizedBox(height: AppSpacing.sm),
          Wrap(
            spacing: AppSpacing.sm,
            children: [
              for (final d in days)
                AppFilterChip(
                  label: gymDayText(context, d),
                  isSelected: d == day,
                  onSelected: (_) => setState(() {
                    _day = d;
                    _sessionId = null;
                  }),
                ),
            ],
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(l10n.bookAvailableSlots, style: textTheme.titleSmall),
          for (final s in slots)
            SessionTile(
              session: s,
              isSelected: s.id == _sessionId,
              onTap: s.isBookable
                  ? () => setState(() => _sessionId = s.id)
                  : null,
            ),
          if (selected != null) ...[
            const SizedBox(height: AppSpacing.lg),
            AppCard(
              child: Text(
                l10n.bookSelectedSlot(
                  gymDayAndTimeText(context, selected.date, selected.time),
                ),
                style: textTheme.titleSmall,
              ),
            ),
            const SizedBox(height: AppSpacing.md),
            AppTextField(label: l10n.bookNote, controller: _note, maxLines: 2),
            const SizedBox(height: AppSpacing.md),
            AppBanner(
              message: service.requiresApproval
                  ? l10n.bookApprovalInfo
                  : l10n.bookNoApprovalInfo,
            ),
          ],
          if (book.status == BookStatus.failure) ...[
            const SizedBox(height: AppSpacing.lg),
            AppBanner(
              message: switch (book.failure!) {
                BookingFailure.sessionFull => l10n.bookErrorFull,
                BookingFailure.alreadyBooked => l10n.bookErrorAlreadyBooked,
                BookingFailure.notBookable => l10n.bookErrorNotBookable,
                BookingFailure.notAllowed => l10n.bookErrorNotAllowed,
                BookingFailure.inProgress => l10n.bookErrorInProgress,
                BookingFailure.network => l10n.bookErrorNetwork,
                BookingFailure.other => l10n.errorMessage,
              },
              status: AppStatus.error,
            ),
          ],
          const SizedBox(height: AppSpacing.lg),
          AppButton(
            label: service.requiresApproval
                ? l10n.bookSubmitRequest
                : l10n.bookSubmit,
            isLoading: book.status == BookStatus.submitting,
            onPressed: selected == null
                ? null
                : () => ref
                      .read(bookSessionProvider.notifier)
                      .submit(
                        selected.id,
                        note: _note.text.trim().isEmpty
                            ? null
                            : _note.text.trim(),
                      ),
          ),
        ],
      ],
    );
  }
}
