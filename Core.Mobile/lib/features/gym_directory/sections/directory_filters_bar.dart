import 'dart:async';

import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The name search, the city chips and the area field.
class DirectoryFiltersBar extends StatefulWidget {
  const DirectoryFiltersBar({
    required this.filters,
    required this.cities,
    required this.onSearch,
    required this.onCity,
    required this.onAllCities,
    required this.onArea,
    super.key,
  });

  final DirectoryFilters filters;
  final List<DirectoryOption> cities;
  final ValueChanged<String> onSearch;
  final ValueChanged<String> onCity;
  final VoidCallback onAllCities;
  final ValueChanged<String> onArea;

  @override
  State<DirectoryFiltersBar> createState() => _DirectoryFiltersBarState();
}

class _DirectoryFiltersBarState extends State<DirectoryFiltersBar> {
  late final _search = TextEditingController(text: widget.filters.search);
  late final _area = TextEditingController(text: widget.filters.area);
  Timer? _searchDebounce;
  Timer? _areaDebounce;

  @override
  void didUpdateWidget(DirectoryFiltersBar old) {
    super.didUpdateWidget(old);
    // "Clear filters" empties the fields too.
    if (old.filters.search.isNotEmpty && widget.filters.search.isEmpty) {
      _searchDebounce?.cancel();
      _search.clear();
    }
    if (old.filters.area.isNotEmpty && widget.filters.area.isEmpty) {
      _areaDebounce?.cancel();
      _area.clear();
    }
  }

  @override
  void dispose() {
    _searchDebounce?.cancel();
    _areaDebounce?.cancel();
    _search.dispose();
    _area.dispose();
    super.dispose();
  }

  /// Waits for a pause in typing, so each letter is not its own request.
  Timer _later(VoidCallback send) =>
      Timer(const Duration(milliseconds: 400), send);

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.sm,
      children: [
        AppTextField(
          label: l10n.directorySearchLabel,
          hint: l10n.directorySearchHint,
          controller: _search,
          textInputAction: TextInputAction.search,
          onChanged: (text) {
            _searchDebounce?.cancel();
            _searchDebounce = _later(() => widget.onSearch(text));
          },
          onSubmitted: (text) {
            _searchDebounce?.cancel();
            widget.onSearch(text);
          },
        ),
        if (widget.cities.isNotEmpty) ...[
          Text(
            l10n.directoryCity,
            style: Theme.of(context).textTheme.labelMedium,
          ),
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            child: Row(
              spacing: AppSpacing.sm,
              children: [
                AppFilterChip(
                  label: l10n.directoryAllCities,
                  isSelected: widget.filters.city == null,
                  onSelected: (_) => widget.onAllCities(),
                ),
                for (final city in widget.cities)
                  AppFilterChip(
                    label: city.name(language),
                    isSelected: widget.filters.city == city.code,
                    onSelected: (_) => widget.onCity(city.code),
                  ),
              ],
            ),
          ),
        ],
        AppTextField(
          label: l10n.directoryArea,
          hint: l10n.directoryAreaHint,
          controller: _area,
          textInputAction: TextInputAction.search,
          onChanged: (text) {
            _areaDebounce?.cancel();
            _areaDebounce = _later(() => widget.onArea(text));
          },
          onSubmitted: (text) {
            _areaDebounce?.cancel();
            widget.onArea(text);
          },
        ),
      ],
    );
  }
}
