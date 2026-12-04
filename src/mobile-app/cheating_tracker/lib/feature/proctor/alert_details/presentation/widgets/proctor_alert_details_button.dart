import 'package:flutter/material.dart';

class ProctorAlertsDetailsButton extends StatelessWidget {
  const new({
    super.key,
    required this.color,
    required this.icon,
    required this.text,
    required this.onTap,
  });
  final Color color;
  final IconData icon;
  final String text;
  final void Function() onTap;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: EdgeInsets.all(12),
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(12),
          color: color.withAlpha(25),
          border: Border.all(color: color, width: 0.5),
        ),
        child: Row(
          mainAxisAlignment: .center,
          children: [
            Icon(icon, color: color, size: 18),
            Text(
              text,
              style: TextStyle(color: color, fontWeight: .bold),
            ),
          ],
        ),
      ),
    );
  }
}
