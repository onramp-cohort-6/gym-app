import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/features/gym_directory/sections/opening_hours_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Everything the directory shows about one gym.
class GymProfileView extends StatelessWidget {
  const GymProfileView({
    required this.gym,
    required this.options,
    required this.onCopyLocation,
    required this.onCopyPhone,
    super.key,
  });

  final DirectoryGym gym;
  final DirectoryOptions options;

  /// Gets `latitude, longitude`.
  final ValueChanged<String> onCopyLocation;
  final ValueChanged<String> onCopyPhone;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final city = options.cityName(gym.city, language);
    final area = gym.area;
    final logo = gym.logoUrl;
    final description = gym.description;
    final phone = gym.phone;
    final location = '${gym.latitude}, ${gym.longitude}';

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.md,
      children: [
        Row(
          spacing: AppSpacing.md,
          children: [
            AppAvatar(
              name: gym.name,
              image: logo == null ? null : NetworkImage(logo),
              size: 64,
            ),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(gym.name, style: textTheme.headlineSmall),
                  Text(
                    area == null ? city : '$city · $area',
                    style: textTheme.bodySmall!.copyWith(
                      color: AppColors.onSurfaceVariant,
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
        if (description != null) Text(description, style: textTheme.bodyMedium),
        _Section(
          title: l10n.directoryAddress,
          child: Text(gym.address, style: textTheme.bodyMedium),
        ),
        _Section(
          title: l10n.directoryMapLocation,
          child: _CopyRow(
            value: location,
            label: l10n.directoryCopyLocation,
            onCopy: () => onCopyLocation(location),
          ),
        ),
        if (phone != null)
          _Section(
            title: l10n.directoryPhone,
            child: _CopyRow(
              value: phone,
              label: l10n.directoryCopyPhone,
              onCopy: () => onCopyPhone(phone),
            ),
          ),
        _Section(
          title: l10n.directoryOpeningHours,
          child: OpeningHoursCard(ranges: gym.openingHours),
        ),
        _Section(
          title: l10n.directoryAmenities,
          child: gym.amenities.isEmpty
              ? Text(l10n.directoryNoAmenities, style: textTheme.bodyMedium)
              : Wrap(
                  spacing: AppSpacing.sm,
                  runSpacing: AppSpacing.sm,
                  children: [
                    for (final code in gym.amenities)
                      AppStatusBadge(
                        label: options.amenityName(code, language),
                      ),
                  ],
                ),
        ),
      ],
    );
  }
}

class _Section extends StatelessWidget {
  const _Section({required this.title, required this.child});

  final String title;
  final Widget child;

  @override
  Widget build(BuildContext context) => AppCard(
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.sm,
      children: [
        Text(title, style: Theme.of(context).textTheme.titleMedium),
        child,
      ],
    ),
  );
}

/// A number with a copy button. Coordinates and phone numbers read left to
/// right in both languages.
class _CopyRow extends StatelessWidget {
  const _CopyRow({
    required this.value,
    required this.label,
    required this.onCopy,
  });

  final String value;
  final String label;
  final VoidCallback onCopy;

  @override
  Widget build(BuildContext context) => Row(
    children: [
      Expanded(
        child: Align(
          alignment: AlignmentDirectional.centerStart,
          child: Text(
            value,
            textDirection: TextDirection.ltr,
            style: Theme.of(context).textTheme.bodyMedium!.tabular,
          ),
        ),
      ),
      AppIconButton(
        icon: Symbols.content_copy,
        label: label,
        onPressed: onCopy,
      ),
    ],
  );
}
