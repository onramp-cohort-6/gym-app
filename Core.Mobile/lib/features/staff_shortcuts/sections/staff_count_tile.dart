import 'package:gymhive/kit/kit.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

/// One thing waiting for staff and how many of it.
class StaffCountTile extends StatelessWidget {
  const StaffCountTile({
    required this.icon,
    required this.title,
    required this.count,
    super.key,
  });

  final IconData icon;
  final String title;
  final int count;

  @override
  Widget build(BuildContext context) {
    final language = Localizations.localeOf(context).languageCode;
    return AppListTile(
      title: title,
      leading: Icon(icon),
      trailing: Text(
        NumberFormat.decimalPattern(language).format(count),
        style: Theme.of(context).textTheme.headlineSmall!.tabular,
      ),
    );
  }
}
