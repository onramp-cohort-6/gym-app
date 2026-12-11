import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

/// Opens a bottom sheet with a title. It moves above the keyboard and scrolls
/// when the content is tall. Completes with the value passed to `pop`.
Future<T?> showAppSheet<T>(
  BuildContext context, {
  required String title,
  required WidgetBuilder builder,
}) {
  return showModalBottomSheet<T>(
    context: context,
    useRootNavigator: true,
    useSafeArea: true,
    isScrollControlled: true,
    builder: (context) => SafeArea(
      top: false,
      child: SingleChildScrollView(
        padding: EdgeInsetsDirectional.only(
          start: AppSpacing.page,
          end: AppSpacing.page,
          bottom: AppSpacing.lg + MediaQuery.viewInsetsOf(context).bottom,
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          spacing: AppSpacing.lg,
          children: [
            Semantics(
              header: true,
              child: Text(title, style: Theme.of(context).textTheme.titleLarge),
            ),
            builder(context),
          ],
        ),
      ),
    ),
  );
}
