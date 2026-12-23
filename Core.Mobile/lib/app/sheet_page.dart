import 'package:material_ui/material_ui.dart';

/// A route shown as a bottom sheet over the page the member came from, so the
/// sheet has an address other features can push without importing it.
class SheetPage<T> extends Page<T> {
  const SheetPage({required this.child, super.key, super.name});

  final Widget child;

  @override
  Route<T> createRoute(BuildContext context) => ModalBottomSheetRoute<T>(
    settings: this,
    isScrollControlled: true,
    useSafeArea: true,
    barrierLabel: MaterialLocalizations.of(context).scrimLabel,
    builder: (context) => child,
  );
}
