import 'package:gymhive/kit/kit.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The challenge's picture, or an icon when it has none or it fails to load.
/// The title is always next to it, so it has no label of its own.
class ChallengeCover extends StatelessWidget {
  const ChallengeCover({required this.url, super.key});

  final String? url;

  @override
  Widget build(BuildContext context) {
    const fallback = Center(
      child: Icon(
        Symbols.emoji_events,
        size: AppSizes.iconLg,
        color: AppColors.onSurfaceVariant,
      ),
    );
    return ExcludeSemantics(
      child: AspectRatio(
        aspectRatio: 16 / 7,
        child: ColoredBox(
          color: AppColors.surfaceElevated,
          child: url == null
              ? fallback
              : Image.network(
                  url!,
                  fit: BoxFit.cover,
                  errorBuilder: (_, _, _) => fallback,
                ),
        ),
      ),
    );
  }
}
