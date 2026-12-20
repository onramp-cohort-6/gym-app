import 'package:flutter/services.dart';
import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The question box and Send button. Disabled while an answer is loading.
class QuestionBox extends StatefulWidget {
  const QuestionBox({required this.onAsk, required this.isBusy, super.key});

  final ValueChanged<String> onAsk;
  final bool isBusy;

  @override
  State<QuestionBox> createState() => _QuestionBoxState();
}

class _QuestionBoxState extends State<QuestionBox> {
  final _controller = TextEditingController();

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  void _send() {
    final text = _controller.text;
    if (text.trim().isEmpty || widget.isBusy) return;
    _controller.clear();
    widget.onAsk(text);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return SafeArea(
      top: false,
      child: Padding(
        padding: const EdgeInsetsDirectional.all(AppSpacing.md),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.end,
          children: [
            Expanded(
              child: AppTextField(
                label: l10n.assistantQuestionLabel,
                controller: _controller,
                hint: l10n.assistantQuestionHint,
                maxLines: 3,
                inputFormatters: [
                  LengthLimitingTextInputFormatter(questionMaxLength),
                ],
              ),
            ),
            const SizedBox(width: AppSpacing.sm),
            IconButton.filled(
              tooltip: l10n.chatSend,
              icon: const Icon(Symbols.send),
              onPressed: widget.isBusy ? null : _send,
            ),
          ],
        ),
      ),
    );
  }
}
