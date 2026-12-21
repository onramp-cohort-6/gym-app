import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Every kit widget on one page, for developers. The route exists only in debug
/// builds, so its texts are written here and not in the ARB files.
class GalleryPage extends ConsumerStatefulWidget {
  const GalleryPage({super.key});

  @override
  ConsumerState<GalleryPage> createState() => _GalleryPageState();
}

class _GalleryPageState extends ConsumerState<GalleryPage> {
  bool _isLargeText = false;
  int _tab = 0;
  int _navIndex = 0;
  bool _isFiltered = true;

  bool get _isArabic => Localizations.localeOf(context).languageCode == 'ar';

  String _t(String en, String ar) => _isArabic ? ar : en;

  void _snack(AppStatus status) => showAppSnackBar(context, switch (status) {
    AppStatus.success => _t('Booking requested', 'تم إرسال طلب الحجز'),
    AppStatus.error => _t('Could not save your changes', 'تعذّر حفظ التغييرات'),
    _ => _t('Changes saved', 'تم حفظ التغييرات'),
  }, status: status);

  @override
  Widget build(BuildContext context) {
    final media = MediaQuery.of(context);
    return MediaQuery(
      data: _isLargeText
          ? media.copyWith(textScaler: const TextScaler.linear(2))
          : media,
      child: Scaffold(
        appBar: AppTopBar(
          title: _t('UI kit', 'مكونات الواجهة'),
          actions: [
            AppIconButton(
              icon: Symbols.format_size,
              label: _t('Toggle large text', 'تبديل حجم النص'),
              onPressed: () => setState(() => _isLargeText = !_isLargeText),
            ),
            AppIconButton(
              icon: Symbols.translate,
              label: _t('Switch to Arabic', 'التبديل إلى الإنجليزية'),
              onPressed: () => ref
                  .read(localeProvider.notifier)
                  .select(Locale(_isArabic ? 'en' : 'ar')),
            ),
          ],
        ),
        // The page scrolls behind the gesture bar, so keep its end clear.
        body: SafeArea(
          top: false,
          child: SingleChildScrollView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.page),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: AppSpacing.section,
              children: [
                if (kDebugMode) _devSession(),
                _typography(),
                _colors(),
                _buttons(),
                _inputs(),
                _cards(),
                _status(),
                _selection(),
                _overlays(),
                _navigation(),
                _states(),
                _patterns(),
              ],
            ),
          ),
        ),
      ),
    );
  }

  /// Sets the fake session and opens the page that state leads to.
  void _setSession(SessionState session, String route) {
    ref.read(sessionProvider.notifier).set(session);
    context.go(route);
  }

  Widget _devSession() {
    return _Section(_t('Dev session', 'جلسة المطور'), [
      Wrap(
        spacing: AppSpacing.sm,
        runSpacing: AppSpacing.sm,
        children: [
          for (final (label, session, route) in [
            (
              _t('Signed out', 'تسجيل الخروج'),
              const SessionState(
                signedIn: false,
                membershipStatus: MembershipStatus.none,
              ),
              AppRoutes.welcome,
            ),
            (
              _t('No gym', 'بدون نادٍ'),
              const SessionState(
                signedIn: true,
                membershipStatus: MembershipStatus.none,
              ),
              AppRoutes.joinGym,
            ),
            (
              _t('Pending approval', 'بانتظار الموافقة'),
              const SessionState(
                signedIn: true,
                membershipStatus: MembershipStatus.pending,
              ),
              AppRoutes.joinGymPending,
            ),
            (
              _t('Active member', 'عضو فعّال'),
              const SessionState(
                signedIn: true,
                membershipStatus: MembershipStatus.active,
              ),
              AppRoutes.home,
            ),
          ])
            AppButton(
              label: label,
              variant: AppButtonVariant.secondary,
              onPressed: () => _setSession(session, route),
            ),
        ],
      ),
    ]);
  }

  Widget _typography() {
    final text = Theme.of(context).textTheme;
    final sample = _t('Train together 123', 'نتدرب معًا 123');
    return _Section('Typography', [
      for (final (name, style) in [
        ('displayLarge', text.displayLarge),
        ('displayMedium', text.displayMedium),
        ('headlineLarge', text.headlineLarge),
        ('headlineMedium', text.headlineMedium),
        ('headlineSmall', text.headlineSmall),
        ('titleLarge', text.titleLarge),
        ('titleMedium', text.titleMedium),
        ('bodyLarge', text.bodyLarge),
        ('bodyMedium', text.bodyMedium),
        ('bodySmall', text.bodySmall),
        ('labelLarge', text.labelLarge),
        ('labelMedium', text.labelMedium),
        ('labelSmall', text.labelSmall),
      ])
        Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            _Caption(name),
            Text(sample, style: style),
          ],
        ),
    ]);
  }

  Widget _colors() {
    return _Section('Colors', [
      Wrap(
        spacing: AppSpacing.md,
        runSpacing: AppSpacing.md,
        children: [
          for (final (name, color) in const [
            ('background', AppColors.background),
            ('surface', AppColors.surface),
            ('surfaceElevated', AppColors.surfaceElevated),
            ('primary', AppColors.primary),
            ('primaryTint', AppColors.primaryTint),
            ('accent', AppColors.accent),
            ('onSurfaceVariant', AppColors.onSurfaceVariant),
            ('outline', AppColors.outline),
            ('border', AppColors.border),
            ('successForeground', AppColors.successForeground),
            ('warningForeground', AppColors.warningForeground),
            ('errorForeground', AppColors.errorForeground),
          ])
            Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Container(
                  width: 96,
                  height: 40,
                  decoration: BoxDecoration(
                    color: color,
                    borderRadius: AppRadii.md,
                    border: Border.all(color: AppColors.outline),
                  ),
                ),
                _Caption(name),
              ],
            ),
        ],
      ),
    ]);
  }

  Widget _buttons() {
    void onPressed() {}
    return _Section('AppButton, AppIconButton, AppSpinner', [
      AppButton(label: _t('Book class', 'احجز الحصة'), onPressed: onPressed),
      AppButton(
        label: _t('Join challenge', 'انضم إلى التحدي'),
        icon: Symbols.trophy,
        onPressed: onPressed,
      ),
      AppButton(
        label: _t('Switch gym', 'تبديل النادي'),
        variant: AppButtonVariant.secondary,
        onPressed: onPressed,
      ),
      AppButton(
        label: _t('Leave gym', 'مغادرة النادي'),
        variant: AppButtonVariant.destructive,
        onPressed: onPressed,
      ),
      AppButton(
        label: _t('Forgot password?', 'نسيت كلمة المرور؟'),
        variant: AppButtonVariant.link,
        expand: false,
        onPressed: onPressed,
      ),
      AppButton(label: _t('Disabled', 'غير مفعّل'), onPressed: null),
      AppButton(
        label: _t('Saving', 'جارٍ الحفظ'),
        isLoading: true,
        onPressed: onPressed,
      ),
      const AppSpinner(),
      Row(
        spacing: AppSpacing.sm,
        children: [
          AppIconButton(
            icon: Symbols.notifications,
            label: _t('Notifications', 'الإشعارات'),
            onPressed: onPressed,
          ),
          AppIconButton(
            icon: Symbols.more_horiz,
            label: _t('More', 'المزيد'),
            isFilled: true,
            onPressed: onPressed,
          ),
          AppIconButton(
            icon: Symbols.send,
            label: _t('Send', 'إرسال'),
            onPressed: null,
          ),
        ],
      ),
    ]);
  }

  Widget _inputs() {
    return _Section('AppTextField', [
      AppTextField(
        label: _t('Email or username', 'البريد الإلكتروني أو اسم المستخدم'),
        hint: 'you@example.com',
      ),
      AppTextField(label: _t('Password', 'كلمة المرور'), isPassword: true),
      AppTextField(
        label: _t('Join code', 'رمز الانضمام'),
        errorText: _t('This code is not valid.', 'هذا الرمز غير صالح.'),
      ),
      AppTextField(
        label: _t('Bio', 'نبذة'),
        helperText: _t('Visible to members.', 'تظهر للأعضاء.'),
        maxLines: 3,
      ),
      AppTextField(label: _t('Disabled', 'غير مفعّل'), isEnabled: false),
    ]);
  }

  Widget _cards() {
    final name = _t('Alex Kareem', 'أليكس كريم');
    return _Section('AppCard, AppListTile, AppAvatar', [
      AppCard(child: Text(_t('A plain card', 'بطاقة عادية'))),
      AppCard(
        onTap: () {},
        child: Text(_t('A card you can tap', 'بطاقة قابلة للنقر')),
      ),
      AppCard(
        padding: EdgeInsetsDirectional.zero,
        child: Column(
          children: [
            AppListTile(
              leading: AppAvatar(name: name),
              title: name,
              subtitle: _t('Trains in the morning', 'يتدرب صباحًا'),
              trailing: const Icon(Symbols.chevron_right),
              onTap: () {},
            ),
            const Divider(),
            AppListTile(
              leading: const Icon(Symbols.language),
              title: _t('Language', 'اللغة'),
              onTap: () {},
            ),
          ],
        ),
      ),
      Row(
        spacing: AppSpacing.md,
        children: [
          AppAvatar(name: name, size: 32),
          AppAvatar(name: name),
          AppAvatar(name: name, size: 64),
        ],
      ),
    ]);
  }

  Widget _status() {
    return _Section('AppStatusBadge', [
      Wrap(
        spacing: AppSpacing.sm,
        runSpacing: AppSpacing.sm,
        children: [
          AppStatusBadge(label: _t('Expired', 'منتهي')),
          AppStatusBadge(
            label: _t('Requested', 'قيد الطلب'),
            status: AppStatus.accent,
          ),
          AppStatusBadge(
            label: _t('Approved', 'مقبول'),
            status: AppStatus.success,
            icon: Symbols.check_circle,
          ),
          AppStatusBadge(
            label: _t('Expires today', 'ينتهي اليوم'),
            status: AppStatus.warning,
          ),
          AppStatusBadge(
            label: _t('Rejected', 'مرفوض'),
            status: AppStatus.error,
          ),
        ],
      ),
    ]);
  }

  Widget _selection() {
    return _Section('AppTabs, AppFilterChip', [
      AppTabs(
        labels: [
          _t('Active', 'نشطة'),
          _t('Joined', 'منضم إليها'),
          _t('Ended', 'منتهية'),
        ],
        selectedIndex: _tab,
        onSelected: (index) => setState(() => _tab = index),
      ),
      Wrap(
        spacing: AppSpacing.sm,
        children: [
          AppFilterChip(
            label: _t('Morning', 'صباحًا'),
            isSelected: _isFiltered,
            onSelected: (value) => setState(() => _isFiltered = value),
          ),
          AppFilterChip(
            label: _t('Evening', 'مساءً'),
            isSelected: !_isFiltered,
            onSelected: (value) => setState(() => _isFiltered = !value),
          ),
        ],
      ),
    ]);
  }

  Widget _overlays() {
    return _Section('showAppSheet, showAppConfirmDialog, showAppSnackBar', [
      AppButton(
        label: _t('Open sheet', 'افتح اللوحة'),
        variant: AppButtonVariant.secondary,
        onPressed: () => showAppSheet<void>(
          context,
          title: _t('Report content', 'الإبلاغ عن محتوى'),
          builder: (context) =>
              AppTextField(label: _t('Reason', 'السبب'), maxLines: 3),
        ),
      ),
      AppButton(
        label: _t('Open dialog', 'افتح مربع الحوار'),
        variant: AppButtonVariant.secondary,
        onPressed: () => showAppConfirmDialog(
          context,
          title: _t('Leave this gym?', 'هل تريد مغادرة النادي؟'),
          message: _t(
            'You can join again with the gym code.',
            'يمكنك الانضمام مجددًا باستخدام رمز النادي.',
          ),
          confirmLabel: _t('Leave gym', 'مغادرة النادي'),
          isDestructive: true,
        ),
      ),
      for (final status in [
        AppStatus.neutral,
        AppStatus.success,
        AppStatus.error,
      ])
        AppButton(
          label: '${_t('Show message', 'أظهر رسالة')}: ${status.name}',
          variant: AppButtonVariant.secondary,
          onPressed: () => _snack(status),
        ),
    ]);
  }

  Widget _navigation() {
    return _Section('AppBottomNav', [
      MediaQuery.removePadding(
        context: context,
        removeTop: true,
        removeBottom: true,
        child: AppBottomNav(
          selectedIndex: _navIndex,
          onSelected: (index) => setState(() => _navIndex = index),
          items: [
            AppNavItem(icon: Symbols.home, label: _t('Home', 'الرئيسية')),
            AppNavItem(
              icon: Symbols.qr_code_scanner,
              label: _t('Check-in', 'تسجيل الحضور'),
              isHighlighted: true,
            ),
            AppNavItem(
              icon: Symbols.chat_bubble,
              label: _t('Chats', 'المحادثات'),
              badgeCount: 3,
            ),
          ],
        ),
      ),
    ]);
  }

  Widget _states() {
    return _Section('AppStateView', [
      const AppCard(child: AppStateView.loading()),
      AppCard(
        child: AppStateView.empty(
          title: _t('No bookings yet', 'لا توجد حجوزات بعد'),
          message: _t(
            'Your booked sessions appear here.',
            'تظهر حصصك المحجوزة هنا.',
          ),
          actionLabel: _t('Browse services', 'تصفح الخدمات'),
          onAction: () {},
        ),
      ),
      AppCard(child: AppStateView.error(onRetry: () {})),
      AppCard(child: AppStateView.offline(onRetry: () {})),
      const AppCard(child: AppStateView.comingSoon()),
      AppStateView.empty(
        title: _t('No messages yet', 'لا توجد رسائل بعد'),
        isCompact: true,
      ),
      AppStateView.error(isCompact: true, onRetry: () {}),
      AppStateView.offline(isCompact: true, onRetry: () {}),
    ]);
  }

  Widget _patterns() {
    void onPressed() {}
    return _Section('AppGymHeader, AppBanner, AppSkeleton, permission', [
      MediaQuery.removePadding(
        context: context,
        removeTop: true,
        child: SizedBox(
          height: 64,
          child: AppGymHeader(
            gymName: _t('Sample Gym', 'نادي تجريبي'),
            onSwitchGym: onPressed,
            onSearch: onPressed,
            onNotifications: onPressed,
            unreadNotifications: 2,
          ),
        ),
      ),
      AppBanner(
        message: _t(
          'Bookings close one hour before a session.',
          'يُغلق الحجز قبل ساعة من موعد الحصة.',
        ),
        onDismiss: onPressed,
      ),
      AppBanner(
        message: _t('Check-in accepted.', 'تم قبول تسجيل الحضور.'),
        status: AppStatus.success,
      ),
      AppBanner(
        message: _t('Your reservation expires today.', 'ينتهي حجزك اليوم.'),
        status: AppStatus.warning,
        actionLabel: _t('View', 'عرض'),
        onAction: onPressed,
      ),
      AppBanner(
        message: _t(
          'Incorrect email, username or password.',
          'البريد الإلكتروني أو اسم المستخدم أو كلمة المرور غير صحيحة.',
        ),
        status: AppStatus.error,
      ),
      const AppSkeletonCard(),
      const AppCard(
        padding: EdgeInsetsDirectional.zero,
        child: AppSkeletonListTile(),
      ),
      const AppCard(child: AppStateView.permissionDenied()),
      const AppStateView.permissionDenied(isCompact: true),
    ]);
  }
}

class _Section extends StatelessWidget {
  const _Section(this.title, this.children);

  final String title;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.md,
      children: [
        Text(
          title,
          textDirection: TextDirection.ltr,
          style: Theme.of(context).textTheme.titleMedium!
              .copyWith(color: AppColors.accent),
        ),
        ...children,
      ],
    );
  }
}

class _Caption extends StatelessWidget {
  const _Caption(this.text);

  final String text;

  @override
  Widget build(BuildContext context) {
    return Text(
      text,
      style: Theme.of(context).textTheme.labelSmall!
          .copyWith(color: AppColors.onSurfaceVariant),
    );
  }
}
