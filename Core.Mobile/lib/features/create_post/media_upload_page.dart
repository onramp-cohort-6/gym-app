import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/create_post/create_post_providers.dart';
import 'package:gymhive/infrastructure/api/media_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// How far the post is: sending the photo, processing, published or failed
/// (design 14).
class MediaUploadPage extends ConsumerWidget {
  const MediaUploadPage({required this.caption, super.key});

  final String caption;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(createPostProvider);
    final notifier = ref.read(createPostProvider.notifier);
    final photo = state.photo;
    // From here the post is saved: leaving goes Home, not back to the form,
    // where it could be sent again.
    final isSaved =
        state.stage == CreatePostStage.processing ||
        state.stage == CreatePostStage.published;

    // A gym switch drops the photo, so there is nothing left to show here.
    ref.listen(createPostProvider, (_, next) {
      if (next.photo == null && context.mounted) context.go(AppRoutes.home);
    });

    return PopScope(
      // Always handled here, so the upload stops before the page closes.
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (didPop) return;
        if (isSaved) return context.go(AppRoutes.home);
        // The post may already be saved, so wait for the answer.
        if (ref.read(createPostProvider).isPosting) return;
        notifier.cancel();
        context.pop();
      },
      child: Scaffold(
        appBar: AppTopBar(title: l10n.screenMediaUpload),
        body: SafeArea(
          top: false,
          child: ListView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.page),
            children: [
              if (photo != null)
                ClipRRect(
                  borderRadius: AppRadii.lg,
                  child: AspectRatio(
                    aspectRatio: state.ratio.size.aspectRatio,
                    child: Semantics(
                      image: true,
                      label: l10n.createPostPhotoLabel,
                      child: RawImage(
                        image: photo,
                        fit: BoxFit.cover,
                        alignment: state.alignment,
                      ),
                    ),
                  ),
                ),
              const SizedBox(height: AppSpacing.lg),
              Semantics(liveRegion: true, child: _status(context, l10n, state)),
              const SizedBox(height: AppSpacing.lg),
              if (state.stage == CreatePostStage.failed)
                AppButton(
                  label: l10n.tryAgain,
                  icon: Symbols.refresh,
                  onPressed: () => notifier.publish(caption),
                ),
              if (isSaved)
                AppButton(
                  label: l10n.createPostDone,
                  onPressed: () => context.go(AppRoutes.home),
                ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _status(
    BuildContext context,
    AppLocalizations l10n,
    CreatePostState state,
  ) => switch (state.stage) {
    CreatePostStage.editing || CreatePostStage.uploading => _StatusCard(
      icon: Symbols.cloud_upload,
      color: AppColors.accent,
      title: l10n.createPostUploading,
      message: l10n.createPostUploadingMessage,
      progress: state.progress,
    ),
    CreatePostStage.processing => _StatusCard(
      icon: Symbols.hourglass_top,
      color: AppColors.accent,
      title: l10n.createPostProcessing,
      message: l10n.createPostProcessingMessage,
    ),
    CreatePostStage.published => _StatusCard(
      icon: Symbols.check_circle,
      color: AppColors.successForeground,
      title: l10n.createPostPublished,
      message: l10n.createPostPublishedMessage,
    ),
    CreatePostStage.failed => _StatusCard(
      icon: Symbols.error,
      color: AppColors.errorForeground,
      title: l10n.createPostFailed,
      message: _errorText(l10n, state.error),
    ),
  };

  String _errorText(AppLocalizations l10n, Object? error) => switch (error) {
    null => l10n.createPostPhotoFailed,
    // The server has no storage for photos, or the route is not built yet.
    ApiException(isNotBuilt: true) ||
    ApiException(code: 'Media.StorageNotConfigured') => l10n.comingSoonMessage,
    ApiException(code: 'Media.Rejected') => l10n.createPostPhotoFailed,
    _ => apiErrorMessage(l10n, error),
  };
}

class _StatusCard extends StatelessWidget {
  const _StatusCard({
    required this.icon,
    required this.color,
    required this.title,
    required this.message,
    this.progress,
  });

  final IconData icon;
  final Color color;
  final String title;
  final String message;
  final double? progress;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(icon, color: color, size: AppSizes.icon),
              const SizedBox(width: AppSpacing.sm),
              Expanded(child: Text(title, style: textTheme.titleMedium)),
            ],
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(
            message,
            style: textTheme.bodyMedium!.copyWith(
              color: AppColors.onSurfaceVariant,
            ),
          ),
          if (progress != null) ...[
            const SizedBox(height: AppSpacing.md),
            LinearProgressIndicator(
              value: progress,
              semanticsLabel: AppLocalizations.of(context)
                  .createPostProgressLabel,
              color: AppColors.primary,
              backgroundColor: AppColors.surfaceElevated,
            ),
          ],
        ],
      ),
    );
  }
}
