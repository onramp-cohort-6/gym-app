import 'package:flutter/services.dart';
import 'package:gymhive/features/post_detail/post_detail_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The text box under the comments. While [replyingTo] has a name it sends a
/// reply to that comment; a reply to a reply is never offered, so the box is
/// only ever answering a main comment.
class CommentComposer extends StatelessWidget {
  const CommentComposer({
    required this.controller,
    required this.isSending,
    required this.onSend,
    required this.onCancelReply,
    this.replyingTo,
    super.key,
  });

  final TextEditingController controller;
  final bool isSending;
  final VoidCallback onSend;
  final VoidCallback onCancelReply;

  /// The author of the comment being answered, or null for a new comment.
  final String? replyingTo;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final name = replyingTo;
    return Material(
      color: AppColors.surface,
      child: DecoratedBox(
        decoration: const BoxDecoration(
          border: BorderDirectional(top: BorderSide(color: AppColors.border)),
        ),
        child: SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsetsDirectional.symmetric(
              horizontal: AppSpacing.page,
              vertical: AppSpacing.sm,
            ),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                if (name != null)
                  Row(
                    children: [
                      Expanded(
                        child: Text(
                          l10n.commentReplyingTo(name),
                          style: textTheme.labelMedium!.copyWith(
                            color: AppColors.onSurfaceVariant,
                          ),
                          overflow: TextOverflow.ellipsis,
                        ),
                      ),
                      AppIconButton(
                        icon: Symbols.close,
                        label: l10n.commentCancelReply,
                        onPressed: onCancelReply,
                      ),
                    ],
                  ),
                ListenableBuilder(
                  listenable: controller,
                  builder: (context, _) => Row(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    spacing: AppSpacing.sm,
                    children: [
                      Expanded(
                        child: TextField(
                          controller: controller,
                          enabled: !isSending,
                          minLines: 1,
                          maxLines: 4,
                          textInputAction: TextInputAction.newline,
                          keyboardType: TextInputType.multiline,
                          inputFormatters: [
                            LengthLimitingTextInputFormatter(commentMaxLength),
                          ],
                          decoration: InputDecoration(
                            hintText: l10n.commentHint,
                          ),
                        ),
                      ),
                      SizedBox(
                        height: AppSizes.touchTarget,
                        child: AppButton(
                          label: l10n.commentSend,
                          expand: false,
                          isLoading: isSending,
                          onPressed: controller.text.trim().isEmpty
                              ? null
                              : onSend,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
