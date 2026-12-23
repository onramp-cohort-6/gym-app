import 'package:gymhive/kit/kit.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// A product photo, or an icon when it has none or it fails to load.
/// The product name is always next to it, so it has no label of its own.
class ShopPhoto extends StatelessWidget {
  const ShopPhoto({required this.url, super.key});

  final String? url;

  @override
  Widget build(BuildContext context) {
    const fallback = Center(
      child: Icon(
        Symbols.shopping_bag,
        size: AppSizes.iconLg,
        color: AppColors.onSurfaceVariant,
      ),
    );
    return ExcludeSemantics(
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
    );
  }
}
