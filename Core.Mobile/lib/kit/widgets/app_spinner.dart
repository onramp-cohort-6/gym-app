import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

/// A small round spinner for a button, a row or a field that is busy. Use
/// [AppStateView.loading] for a whole page and the skeletons for content.
class AppSpinner extends StatelessWidget {
  const AppSpinner({this.size = AppSizes.iconSm, super.key});

  final double size;

  @override
  Widget build(BuildContext context) {
    return SizedBox.square(
      dimension: size,
      child: const CircularProgressIndicator(strokeWidth: 2),
    );
  }
}
