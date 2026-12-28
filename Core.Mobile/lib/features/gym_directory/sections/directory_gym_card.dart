import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

/// One gym in the list: logo, name, and where it is.
class DirectoryGymCard extends StatelessWidget {
  const DirectoryGymCard({
    required this.gym,
    required this.cityName,
    required this.onTap,
    super.key,
  });

  final DirectoryGymRow gym;
  final String cityName;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final area = gym.area;
    final logo = gym.logoUrl;
    return AppCard(
      padding: EdgeInsetsDirectional.zero,
      child: AppListTile(
        leading: AppAvatar(
          name: gym.name,
          image: logo == null ? null : NetworkImage(logo),
        ),
        title: gym.name,
        subtitle: area == null ? cityName : '$cityName · $area',
        onTap: onTap,
      ),
    );
  }
}
