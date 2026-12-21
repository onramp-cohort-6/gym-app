import 'package:flutter/services.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The message box and Send button. Empty (or blank) text cannot be sent.
class Composer extends StatefulWidget {
  const Composer({required this.onSend, super.key});

  /// Returns false when the message was not sent, so the text stays.
  final Future<bool> Function(String text) onSend;

  @override
  State<Composer> createState() => _ComposerState();
}

class _ComposerState extends State<Composer> {
  final _controller = TextEditingController();
  bool _isSending = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final text = _controller.text;
    if (text.trim().isEmpty || _isSending) return;
    setState(() => _isSending = true);
    final ok = await widget.onSend(text);
    if (!mounted) return;
    if (ok) _controller.clear();
    setState(() => _isSending = false);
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
                label: l10n.chatMessageLabel,
                controller: _controller,
                hint: l10n.chatMessageHint,
                maxLines: 4,
                textInputAction: TextInputAction.newline,
                inputFormatters: [
                  LengthLimitingTextInputFormatter(messageMaxLength),
                ],
              ),
            ),
            const SizedBox(width: AppSpacing.sm),
            IconButton.filled(
              tooltip: l10n.chatSend,
              icon: _isSending
                  ? const SizedBox.square(
                      dimension: 18,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Icon(Symbols.send),
              onPressed: _isSending ? null : _send,
            ),
          ],
        ),
      ),
    );
  }
}
