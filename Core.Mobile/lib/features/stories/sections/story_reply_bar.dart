import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Writes a direct message to the author, a training partner.
class StoryReplyBar extends StatelessWidget {
  const StoryReplyBar({
    required this.controller,
    required this.focusNode,
    required this.isSending,
    required this.onSend,
    super.key,
  });

  final TextEditingController controller;
  final FocusNode focusNode;
  final bool isSending;
  final VoidCallback onSend;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return Row(
      spacing: AppSpacing.sm,
      children: [
        Expanded(
          child: TextField(
            controller: controller,
            focusNode: focusNode,
            minLines: 1,
            maxLines: 4,
            maxLength: 2000,
            textInputAction: TextInputAction.send,
            onSubmitted: (_) => onSend(),
            decoration: InputDecoration(
              hintText: l10n.storyReplyHint,
              hintMaxLines: 1,
              counterText: '',
            ),
          ),
        ),
        AppIconButton(
          icon: Symbols.send,
          label: l10n.storyReplySend,
          isFilled: true,
          onPressed: isSending ? null : onSend,
        ),
      ],
    );
  }
}

/// Opens the list of who saw the member's own story.
class StoryViewersButton extends StatelessWidget {
  const StoryViewersButton({required this.onPressed, super.key});

  final VoidCallback onPressed;

  @override
  Widget build(BuildContext context) => AppButton(
    label: AppLocalizations.of(context).storyViewersButton,
    icon: Symbols.visibility,
    variant: AppButtonVariant.secondary,
    onPressed: onPressed,
  );
}
