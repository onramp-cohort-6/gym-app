import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/post_detail/post_detail_models.dart';
import 'package:gymhive/features/post_detail/post_detail_providers.dart';
import 'package:gymhive/features/post_detail/sections/comment_composer.dart';
import 'package:gymhive/features/post_detail/sections/comment_thread.dart';
import 'package:gymhive/features/post_detail/sections/post_body.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

enum _PostAction { report, delete }

/// One post with its comments and their replies (design 12). Comments are
/// text only and replies go one level deep.
class PostDetailPage extends ConsumerStatefulWidget {
  const PostDetailPage({required this.postId, super.key});

  final String postId;

  @override
  ConsumerState<PostDetailPage> createState() => _PostDetailPageState();
}

class _PostDetailPageState extends ConsumerState<PostDetailPage> {
  final _text = TextEditingController();
  final _scroll = ScrollController();

  /// The main comment the box is answering, or null for a new comment.
  CommentDto? _replyTo;
  var _isSending = false;

  /// How far before the end the next page is asked for, in screen heights.
  static const _nearEnd = 1.5;

  @override
  void initState() {
    super.initState();
    _scroll.addListener(_loadMoreNearEnd);
  }

  @override
  void dispose() {
    _scroll.dispose();
    _text.dispose();
    super.dispose();
  }

  CommentsNotifier get _comments =>
      ref.read(commentsProvider(widget.postId).notifier);

  void _toast(String message, {AppStatus status = AppStatus.error}) {
    if (!mounted) return;
    showAppSnackBar(context, message, status: status);
  }

  Future<void> _send() async {
    final body = _text.text.trim();
    if (body.isEmpty || _isSending) return;
    final l10n = AppLocalizations.of(context);
    setState(() => _isSending = true);
    final error = await _comments.send(body, parentId: _replyTo?.id);
    if (!mounted) return;
    setState(() => _isSending = false);
    if (error != null) {
      _toast(apiErrorMessage(l10n, error));
      return;
    }
    _text.clear();
    setState(() => _replyTo = null);
  }

  Future<void> _deleteComment(CommentDto comment) async {
    final l10n = AppLocalizations.of(context);
    final confirmed = await showAppConfirmDialog(
      context,
      title: l10n.commentDeleteTitle,
      message: l10n.commentDeleteMessage,
      confirmLabel: l10n.commentDelete,
      isDestructive: true,
    );
    if (!confirmed || !mounted) return;
    final error = await _comments.delete(comment.id);
    if (error != null) _toast(apiErrorMessage(l10n, error));
    if (_replyTo?.id == comment.id && mounted) setState(() => _replyTo = null);
  }

  Future<void> _deletePost() async {
    final l10n = AppLocalizations.of(context);
    final confirmed = await showAppConfirmDialog(
      context,
      title: l10n.postDetailDeleteTitle,
      message: l10n.postDetailDeleteMessage,
      confirmLabel: l10n.postDetailDelete,
      isDestructive: true,
    );
    if (!confirmed || !mounted) return;
    final error = await _comments.deletePost();
    if (!mounted) return;
    if (error != null) {
      _toast(apiErrorMessage(l10n, error));
      return;
    }
    _toast(l10n.postDetailDeleted, status: AppStatus.success);
    context.canPop() ? context.pop() : context.go(AppRoutes.home);
  }

  /// Asks for the next page of comments near the end of the list. Also run
  /// after every build, so a first page that does not fill the screen loads
  /// the next one too.
  void _loadMoreNearEnd() {
    if (!mounted || !_scroll.hasClients) return;
    final position = _scroll.position;
    if (position.extentAfter < position.viewportDimension * _nearEnd) {
      _comments.loadMore();
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final post = ref.watch(postProvider(widget.postId));
    final ownUserId = ref.watch(ownUserIdProvider).value;
    void retry() => ref.invalidate(postProvider(widget.postId));

    final loaded = post.value;
    final isOwnPost =
        loaded != null &&
        ownUserId != null &&
        loaded.author.userId == ownUserId;

    return Scaffold(
      appBar: AppTopBar(
        title: l10n.screenPostDetail,
        actions: [
          if (loaded != null && isPostReadable(loaded))
            PopupMenuButton<_PostAction>(
              tooltip: l10n.postDetailOptions,
              icon: const Icon(Symbols.more_vert),
              onSelected: (action) => switch (action) {
                _PostAction.report => context.push(
                  AppRoutes.reportContent(
                    type: 'post',
                    targetId: widget.postId,
                  ),
                ),
                _PostAction.delete => _deletePost(),
              },
              itemBuilder: (context) => [
                PopupMenuItem(
                  value: _PostAction.report,
                  child: Text(l10n.postDetailReport),
                ),
                if (isOwnPost)
                  PopupMenuItem(
                    value: _PostAction.delete,
                    child: Text(
                      l10n.postDetailDelete,
                      style: const TextStyle(color: AppColors.errorForeground),
                    ),
                  ),
              ],
            ),
        ],
      ),
      body: switch (post) {
        AsyncData(:final value) when isPostReadable(value) => Column(
          children: [
            Expanded(child: _content(value, ownUserId)),
            CommentComposer(
              controller: _text,
              isSending: _isSending,
              replyingTo: _replyTo?.author.displayName,
              onSend: _send,
              onCancelReply: () => setState(() => _replyTo = null),
            ),
          ],
        ),
        AsyncData() => _unavailable(l10n),
        AsyncError(:final error)
            when error is ApiException && error.isNotBuilt =>
          const AppStateView.comingSoon(),
        AsyncError(:final error)
            when error is ApiException && error.status == 404 =>
          _unavailable(l10n),
        AsyncError(:final error)
            when error is ApiException &&
                error.kind == ApiFailureKind.network =>
          AppStateView.offline(onRetry: retry),
        AsyncError() => AppStateView.error(onRetry: retry),
        _ => ListView(
          physics: const NeverScrollableScrollPhysics(),
          padding: const EdgeInsetsDirectional.all(AppSpacing.page),
          children: const [
            AppSkeletonCard(),
            SizedBox(height: AppSpacing.lg),
            AppSkeletonCard(),
          ],
        ),
      },
    );
  }

  Widget _unavailable(AppLocalizations l10n) => AppStateView.empty(
    icon: Symbols.visibility_off,
    title: l10n.postDetailUnavailableTitle,
    message: l10n.postDetailUnavailableMessage,
  );

  Widget _content(PostDto post, String? ownUserId) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final comments = ref.watch(commentsProvider(widget.postId));

    final List<Widget> commentWidgets = switch (comments) {
      AsyncData(:final value)
          when value.comments.isEmpty && value.nextCursor == null =>
        [
          AppStateView.empty(
            icon: Symbols.chat_bubble,
            title: l10n.commentsEmptyTitle,
            message: l10n.commentsEmptyMessage,
            isCompact: true,
          ),
        ],
      AsyncData(:final value) => [
        for (final comment in value.comments)
          CommentThread(
            key: ValueKey(comment.id),
            comment: comment,
            replies: value.replies[comment.id],
            ownUserId: ownUserId,
            isReplyTarget: _replyTo?.id == comment.id,
            onReply: () => setState(() => _replyTo = comment),
            onToggleReplies: () => _comments.toggleReplies(comment.id),
            onMoreReplies: () => _comments.loadMoreReplies(comment.id),
            onReport: (target) => context.push(
              AppRoutes.reportContent(type: 'comment', targetId: target.id),
            ),
            onDelete: _deleteComment,
          ),
        if (value.loadMoreFailed)
          AppStateView.error(
            message: l10n.commentsLoadMoreFailed,
            onRetry: () => _comments.loadMore(retry: true),
            isCompact: true,
          )
        else if (value.isLoadingMore)
          const AppStateView.loading(),
      ],
      AsyncError(:final error)
          when error is ApiException && error.kind == ApiFailureKind.network =>
        [
          AppStateView.offline(
            onRetry: () => ref.invalidate(commentsProvider(widget.postId)),
            isCompact: true,
          ),
        ],
      AsyncError() => [
        AppStateView.error(
          onRetry: () => ref.invalidate(commentsProvider(widget.postId)),
          isCompact: true,
        ),
      ],
      _ => const [AppSkeletonCard()],
    };

    WidgetsBinding.instance.addPostFrameCallback((_) => _loadMoreNearEnd());
    return RefreshIndicator(
      onRefresh: () => _comments.refresh(),
      child: ListView(
        controller: _scroll,
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        children: [
          PostBody(post: post),
          const SizedBox(height: AppSpacing.section),
          Semantics(
            header: true,
            child: Text(
              l10n.commentsTitle.toUpperCase(),
              semanticsLabel: l10n.commentsTitle,
              style: textTheme.headlineSmall,
            ),
          ),
          const SizedBox(height: AppSpacing.md),
          ...commentWidgets.expand(
            (w) => [w, const SizedBox(height: AppSpacing.sm)],
          ),
        ],
      ),
    );
  }
}
