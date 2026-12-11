import 'package:material_ui/material_ui.dart';

void main() => runApp(const GymhiveApp());

/// A start screen that proves the project runs. The app shell replaces it.
class GymhiveApp extends StatelessWidget {
  const GymhiveApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'GYMHIVE',
      theme: ThemeData(brightness: Brightness.dark),
      home: const Scaffold(body: Center(child: Text('GYMHIVE'))),
    );
  }
}
