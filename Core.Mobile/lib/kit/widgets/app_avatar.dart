import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

/// A round photo, or the initials of [name] when there is no photo or it fails
/// to load.
class AppAvatar extends StatelessWidget {
  const AppAvatar({required this.name, this.image, this.size = 40, super.key});

  final String name;
  final ImageProvider? image;
  final double size;

  @override
  Widget build(BuildContext context) {
    final initials = Center(
      child: Text(
        _initials(name),
        textScaler: TextScaler.noScaling,
        style: Theme.of(context).textTheme.titleMedium!
            .copyWith(fontSize: size * 0.36),
      ),
    );
    return Semantics(
      label: name,
      image: true,
      excludeSemantics: true,
      child: Container(
        width: size,
        height: size,
        clipBehavior: Clip.antiAlias,
        decoration: const BoxDecoration(
          color: AppColors.surfaceElevated,
          shape: BoxShape.circle,
        ),
        child: image == null
            ? initials
            : Image(
                image: image!,
                fit: BoxFit.cover,
                errorBuilder: (context, error, stackTrace) => initials,
              ),
      ),
    );
  }

  static String _initials(String name) {
    final words = name.trim().split(RegExp(r'\s+'));
    final letters = words.length > 1 ? [words.first, words.last] : words;
    return letters.map((word) => word.characters.take(1)).join().toUpperCase();
  }
}
