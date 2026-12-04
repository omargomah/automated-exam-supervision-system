import 'package:cheating_tracker/feature/proctor/alert_details/presentation/screens/proctor_alert_details_screen.dart';
import 'package:cheating_tracker/feature/proctor/app-section/presentation/screens/proctor_app_section.dart';
import 'package:flutter/material.dart';

abstract class AppRoutes {
  static const String initialRoute = 'proctor_app_section';
  static const String proctorAlertDetailsRoute = 'proctor_alert_details';

  static Map<String, Widget Function(BuildContext)> router() {
    return {
      'proctor_app_section': (context) => const ProctorAppSection(),
      'proctor_alert_details': (context) => const ProctorAlertDetailsScreen(),
    };
  }
}
