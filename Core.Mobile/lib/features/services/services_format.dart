import 'package:flutter/widgets.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';

String _language(BuildContext context) =>
    Localizations.localeOf(context).languageCode;

/// The informational price in the gym's currency, or "Included".
String priceText(BuildContext context, Service service) {
  final price = service.price;
  if (price == null) return AppLocalizations.of(context).priceIncluded;
  return NumberFormat.simpleCurrency(
    locale: _language(context),
    name: service.currency,
    decimalDigits: price == price.roundToDouble() ? 0 : 2,
  ).format(price);
}

String dayText(BuildContext context, DateTime date) =>
    DateFormat.MMMEd(_language(context)).format(date);

String timeText(BuildContext context, DateTime date) =>
    DateFormat.jm(_language(context)).format(date);

String dayAndTimeText(BuildContext context, DateTime date) =>
    '${dayText(context, date)} · ${timeText(context, date)}';

String kindText(AppLocalizations l10n, ServiceKind kind) => switch (kind) {
  ServiceKind.groupClass => l10n.serviceKindClass,
  ServiceKind.personal => l10n.serviceKindPersonal,
};
