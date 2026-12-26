import 'dart:ui' as ui;

import 'package:gymhive/features/create_post/create_post_photo.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The photo as it will be posted. The member drags it to choose which part
/// is kept.
class PhotoEditor extends StatelessWidget {
  const PhotoEditor({
    required this.photo,
    required this.ratio,
    required this.alignment,
    required this.onDrag,
    required this.onRemove,
    super.key,
  });

  final ui.Image photo;
  final PhotoRatio ratio;
  final Alignment alignment;
  final void Function(Offset delta, Size box) onDrag;
  final VoidCallback onRemove;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    // Only one direction has hidden parts. The other is left to the page, so
    // the member can still scroll from the photo.
    final isWide = photo.width * ratio.height > photo.height * ratio.width;

    return ClipRRect(
      borderRadius: AppRadii.lg,
      child: AspectRatio(
        aspectRatio: ratio.size.aspectRatio,
        child: LayoutBuilder(
          builder: (context, constraints) {
            void drag(DragUpdateDetails details) =>
                onDrag(details.delta, constraints.biggest);
            return Stack(
              fit: StackFit.expand,
              children: [
                GestureDetector(
                  onHorizontalDragUpdate: isWide ? drag : null,
                  onVerticalDragUpdate: isWide ? null : drag,
                  child: Semantics(
                    image: true,
                    label: l10n.createPostPhotoLabel,
                    child: RawImage(
                      image: photo,
                      fit: BoxFit.cover,
                      alignment: alignment,
                    ),
                  ),
                ),
                PositionedDirectional(
                  top: AppSpacing.sm,
                  end: AppSpacing.sm,
                  child: AppIconButton(
                    icon: Symbols.close,
                    label: l10n.createPostRemove,
                    isFilled: true,
                    onPressed: onRemove,
                  ),
                ),
              ],
            );
          },
        ),
      ),
    );
  }
}
