import 'package:material_ui/material_ui.dart';

/// The bar at the top of a page. The back button appears by itself when there
/// is a page to go back to.
class AppTopBar extends StatelessWidget implements PreferredSizeWidget {
  const AppTopBar({required this.title, this.actions = const [], super.key});

  final String title;
  final List<Widget> actions;

  @override
  Size get preferredSize => const Size.fromHeight(kToolbarHeight);

  @override
  Widget build(BuildContext context) {
    // Arabic has no capital letters, so this changes English only.
    return AppBar(
      title: Text(title.toUpperCase(), semanticsLabel: title),
      actions: actions,
    );
  }
}
