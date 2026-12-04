import 'package:cheating_tracker/core/theme/app_colors.dart';
import 'package:cheating_tracker/feature/proctor/alert_details/presentation/widgets/proctor_alert_details_button.dart';
import 'package:cheating_tracker/feature/proctor/alert_details/presentation/widgets/proctor_alert_details_reason_card.dart';
import 'package:flutter/material.dart';

class ProctorAlertDetailsScreen extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.backgroundColor,
      appBar: AppBar(title: Text("Alert Details")),
      body: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          spacing: 12,
          crossAxisAlignment: .start,
          children: [
            Container(
              height: 200,
              decoration: BoxDecoration(
                color: Colors.black,
                borderRadius: BorderRadius.circular(12),
                boxShadow: [
                  BoxShadow(
                    color: Colors.black.withAlpha(10),
                    blurRadius: 10,
                    offset: const Offset(0, 4),
                  ),
                ],
              ),
            ),
            Row(
              mainAxisAlignment: .spaceBetween,
              children: [
                Text(
                  "John Doe",
                  style: Theme.of(context).textTheme.titleLarge!
                      .copyWith(color: AppColors.bodyFontColor),
                ),
                Container(
                  padding: EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                  decoration: BoxDecoration(
                    color: AppColors.dangerColor.withAlpha(25),
                    borderRadius: BorderRadius.circular(30),
                    border: Border.all(
                      width: 0.5,
                      color: AppColors.dangerColor,
                    ),
                  ),
                  child: Text(
                    "Critical",
                    style: TextStyle(
                      color: AppColors.dangerColor,
                      fontSize: 10,
                    ),
                  ),
                ),
              ],
            ),
            ProctorAlertDetailsReasonCard(
              reason: "Multiple faces detected",
              confidence: 94,
            ),
            Spacer(),
            Row(
              spacing: 12,
              children: [
                Expanded(
                  child: ProctorAlertsDetailsButton(
                    color: AppColors.dangerColor,
                    icon: Icons.task_alt,
                    text: " Confirm",
                    onTap: () {},
                  ),
                ),
                Expanded(
                  child: ProctorAlertsDetailsButton(
                    color: AppColors.safeColor,
                    icon: Icons.cancel_outlined,
                    text: " Reject",
                    onTap: () {},
                  ),
                ),
              ],
            ),
            ProctorAlertsDetailsButton(
              color: AppColors.bodyFontColor,
              icon: Icons.description_outlined,
              text: " Add Contextual Notes",
              onTap: () {},
            ),
          ],
        ),
      ),
    );
  }
}
