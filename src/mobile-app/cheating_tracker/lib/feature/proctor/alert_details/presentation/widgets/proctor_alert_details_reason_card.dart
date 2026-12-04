import 'package:cheating_tracker/core/theme/app_colors.dart';
import 'package:flutter/material.dart';

class ProctorAlertDetailsReasonCard extends StatelessWidget {
  const new({super.key, required this.reason, required this.confidence});
  final String reason;
  final int confidence;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: .infinity,
      padding: EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: AppColors.containerColor,
        borderRadius: BorderRadius.circular(12),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withAlpha(10),
            blurRadius: 10,
            offset: const Offset(0, 4),
          ),
        ],
      ),
      child: Column(
        crossAxisAlignment: .start,
        children: [
          Text(
            "AI Detection Reason:",
            style: Theme.of(context).textTheme.bodyMedium,
          ),
          Text(
            "$reason. Confidence score: ${confidence.toString()}%.",
            style: Theme.of(context).textTheme.bodySmall,
          ),
        ],
      ),
    );
  }
}
