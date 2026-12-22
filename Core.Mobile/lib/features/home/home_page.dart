import 'package:flutter/widgets.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/placeholder_page.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';

class HomePage extends StatelessWidget {
  const HomePage({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return PlaceholderPage(
      title: l10n.navHome,
      actions: [
        AppIconButton(
          icon: Symbols.notifications,
          label: l10n.notifications,
          onPressed: () => context.go(AppRoutes.notifications),
        ),
      ],
    );
  }
}
