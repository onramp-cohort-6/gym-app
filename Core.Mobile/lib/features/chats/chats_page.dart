import 'package:flutter/widgets.dart';
import 'package:gymhive/app/placeholder_page.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';

class ChatsPage extends StatelessWidget {
  const ChatsPage({super.key});

  @override
  Widget build(BuildContext context) {
    return PlaceholderPage(title: AppLocalizations.of(context).navChats);
  }
}
