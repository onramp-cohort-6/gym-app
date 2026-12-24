import 'package:gymhive/features/home/home_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// A post's picture at full width. Its place is kept free from the size the
/// API gives, so nothing moves when the picture arrives or fails.
class PostImage extends StatelessWidget {
  const PostImage({
    required this.url,
    required this.width,
    required this.height,
    this.isReel = false,
    super.key,
  });

  final String? url;
  final int? width;
  final int? height;

  /// Shows a play icon over the picture.
  final bool isReel;

  @override
  Widget build(BuildContext context) {
    final url = this.url;
    const placeholder = ColoredBox(
      color: AppColors.surfaceElevated,
      child: SizedBox.expand(),
    );
    return AspectRatio(
      aspectRatio: postAspectRatio(width, height),
      child: Stack(
        fit: StackFit.expand,
        children: [
          placeholder,
          if (url != null)
            LayoutBuilder(
              builder: (context, constraints) => Image.network(
                url,
                fit: BoxFit.cover,
                // Decoded at the size it is shown, to save memory.
                cacheWidth:
                    (constraints.maxWidth *
                            MediaQuery.devicePixelRatioOf(context))
                        .ceil(),
                excludeFromSemantics: true,
                errorBuilder: (context, error, stackTrace) => placeholder,
              ),
            ),
          if (isReel)
            Center(
              child: DecoratedBox(
                decoration: const BoxDecoration(
                  color: AppColors.background,
                  shape: BoxShape.circle,
                ),
                child: Padding(
                  padding: const EdgeInsetsDirectional.all(AppSpacing.sm),
                  child: Icon(
                    Symbols.play_arrow,
                    size: AppSizes.iconLg,
                    semanticLabel: AppLocalizations.of(context).homeReel,
                  ),
                ),
              ),
            ),
        ],
      ),
    );
  }
}
