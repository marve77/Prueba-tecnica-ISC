import 'package:flutter/material.dart';

abstract final class AppColors {
  static const ink = Color(0xff20333e);
  static const muted = Color(0xff566875);
  static const accent = Color(0xff245d73);
  static const canvas = Color(0xfff4f6f7);
  static const line = Color(0xffdbe2e6);
  static const soft = Color(0xffedf3f5);
}

ThemeData proformasTheme() {
  final scheme = ColorScheme.fromSeed(seedColor: AppColors.accent).copyWith(
    primary: AppColors.accent,
    onPrimary: Colors.white,
    surface: Colors.white,
    onSurface: AppColors.ink,
    onSurfaceVariant: AppColors.muted,
    outline: const Color(0xff83939d),
    outlineVariant: AppColors.line,
  );
  final base = ThemeData(useMaterial3: true, colorScheme: scheme);
  final border = OutlineInputBorder(
    borderRadius: BorderRadius.circular(8),
    borderSide: const BorderSide(color: Color(0xffb5c1c9)),
  );
  return base.copyWith(
    scaffoldBackgroundColor: AppColors.canvas,
    textTheme: base.textTheme.copyWith(
      headlineMedium: const TextStyle(
          fontSize: 28,
          height: 1.2,
          fontWeight: FontWeight.w700,
          color: AppColors.ink,
          letterSpacing: -.6),
      titleLarge: const TextStyle(
          fontSize: 20,
          height: 1.3,
          fontWeight: FontWeight.w600,
          color: AppColors.ink),
      titleMedium: const TextStyle(
          fontSize: 16,
          height: 1.4,
          fontWeight: FontWeight.w600,
          color: AppColors.ink),
      bodyMedium:
          const TextStyle(fontSize: 14, height: 1.5, color: AppColors.ink),
      bodySmall:
          const TextStyle(fontSize: 12, height: 1.5, color: AppColors.muted),
    ),
    appBarTheme: const AppBarTheme(
      backgroundColor: Colors.white,
      foregroundColor: AppColors.ink,
      surfaceTintColor: Colors.transparent,
      elevation: 0,
      scrolledUnderElevation: 0,
      toolbarHeight: 64,
      titleTextStyle: TextStyle(
          fontSize: 18, fontWeight: FontWeight.w600, color: AppColors.ink),
      shape: Border(bottom: BorderSide(color: AppColors.line)),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: Colors.white,
      contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 17),
      border: border,
      enabledBorder: border,
      disabledBorder:
          border.copyWith(borderSide: const BorderSide(color: AppColors.line)),
      focusedBorder: border.copyWith(
          borderSide: const BorderSide(color: AppColors.accent, width: 2)),
      labelStyle: const TextStyle(fontSize: 14, color: AppColors.muted),
      floatingLabelStyle:
          const TextStyle(color: AppColors.accent, fontWeight: FontWeight.w600),
    ),
    filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
      minimumSize: const Size(48, 48),
      padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
      textStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600),
    )),
    outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
      minimumSize: const Size(48, 48),
      padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 14),
      side: const BorderSide(color: Color(0xff9aadb8)),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
    )),
    textSelectionTheme: const TextSelectionThemeData(
      cursorColor: AppColors.accent,
      selectionColor: Color(0xffc8dfe9),
      selectionHandleColor: AppColors.accent,
    ),
    dividerTheme:
        const DividerThemeData(color: AppColors.line, thickness: 1, space: 1),
    tooltipTheme: TooltipThemeData(
      decoration: BoxDecoration(
          color: AppColors.ink, borderRadius: BorderRadius.circular(6)),
      textStyle: const TextStyle(color: Colors.white, fontSize: 12),
    ),
    snackBarTheme: SnackBarThemeData(
      behavior: SnackBarBehavior.floating,
      backgroundColor: AppColors.ink,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
    ),
  );
}

const numericStyle = TextStyle(fontFeatures: [FontFeature.tabularFigures()]);

String amount(dynamic value) => value is num ? value.toStringAsFixed(2) : '—';

class SurfacePanel extends StatelessWidget {
  const SurfacePanel(
      {super.key,
      required this.child,
      this.padding = const EdgeInsets.all(24)});
  final Widget child;
  final EdgeInsetsGeometry padding;
  @override
  Widget build(BuildContext context) => DecoratedBox(
        decoration: BoxDecoration(
            color: Colors.white,
            border: Border.all(color: AppColors.line),
            borderRadius: BorderRadius.circular(12)),
        child: Padding(padding: padding, child: child),
      );
}

enum NoticeKind { info, success, warning, error }

class InlineNotice extends StatelessWidget {
  const InlineNotice(
      {super.key, required this.text, this.kind = NoticeKind.info});
  final String text;
  final NoticeKind kind;
  @override
  Widget build(BuildContext context) {
    final (foreground, background, icon) = switch (kind) {
      NoticeKind.error => (
          const Color(0xff922e32),
          const Color(0xffffeeee),
          Icons.error_outline
        ),
      NoticeKind.warning => (
          const Color(0xff785012),
          const Color(0xfffff5e1),
          Icons.info_outline
        ),
      NoticeKind.success => (
          const Color(0xff246347),
          const Color(0xffedf7f0),
          Icons.check_circle_outline
        ),
      NoticeKind.info => (AppColors.accent, AppColors.soft, Icons.info_outline),
    };
    return Semantics(
      liveRegion: true,
      child: Container(
        margin: const EdgeInsets.only(bottom: 16),
        padding: const EdgeInsets.all(14),
        decoration: BoxDecoration(
            color: background, borderRadius: BorderRadius.circular(8)),
        child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Icon(icon, size: 20, color: foreground),
          const SizedBox(width: 10),
          Expanded(
              child:
                  Text(text, style: TextStyle(color: foreground, height: 1.5))),
        ]),
      ),
    );
  }
}

class StateBadge extends StatelessWidget {
  const StateBadge({super.key, required this.label, this.muted = false});
  final String label;
  final bool muted;
  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
        decoration: BoxDecoration(
            color: muted ? AppColors.canvas : AppColors.soft,
            borderRadius: BorderRadius.circular(6)),
        child: Text(label,
            style: TextStyle(
                fontSize: 12,
                fontWeight: FontWeight.w600,
                color: muted ? AppColors.muted : AppColors.accent)),
      );
}

class FieldGrid extends StatelessWidget {
  const FieldGrid({super.key, required this.children});
  final List<Widget> children;
  @override
  Widget build(BuildContext context) => LayoutBuilder(builder: (context, size) {
        final columns = size.maxWidth >= 760
            ? 3
            : size.maxWidth >= 480
                ? 2
                : 1;
        final width = (size.maxWidth - 16 * (columns - 1)) / columns;
        return Wrap(spacing: 16, runSpacing: 20, children: [
          for (final child in children) SizedBox(width: width, child: child)
        ]);
      });
}

class SectionHeading extends StatelessWidget {
  const SectionHeading(
      {super.key, required this.title, this.description, this.trailing});
  final String title;
  final String? description;
  final Widget? trailing;
  @override
  Widget build(BuildContext context) =>
      Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Expanded(
            child:
                Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Text(title, style: Theme.of(context).textTheme.titleMedium),
          if (description != null) ...[
            const SizedBox(height: 4),
            Text(description!, style: Theme.of(context).textTheme.bodySmall)
          ],
        ])),
        if (trailing != null) ...[const SizedBox(width: 12), trailing!],
      ]);
}

class LoadingRows extends StatelessWidget {
  const LoadingRows({super.key});
  @override
  Widget build(BuildContext context) => Semantics(
      label: 'Cargando documentos',
      child: Column(children: [
        const LinearProgressIndicator(minHeight: 2),
        for (var i = 0; i < 3; i++)
          Padding(
            padding: const EdgeInsets.all(24),
            child: Row(children: [
              Container(
                  width: 38,
                  height: 38,
                  decoration: BoxDecoration(
                      color: AppColors.canvas,
                      borderRadius: BorderRadius.circular(6))),
              const SizedBox(width: 16),
              Expanded(
                  child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                    Container(width: 140, height: 12, color: AppColors.canvas),
                    const SizedBox(height: 10),
                    Container(height: 10, color: AppColors.canvas),
                  ])),
            ]),
          ),
      ]));
}
