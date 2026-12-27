import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/create_post/create_post_photo.dart';
import 'package:gymhive/features/create_post/create_post_providers.dart';
import 'package:gymhive/features/create_post/sections/photo_editor.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Write a post: one photo from the gallery, cropped to a feed shape, and a
/// caption (design 13).
class CreatePostPage extends ConsumerStatefulWidget {
  const CreatePostPage({super.key});

  @override
  ConsumerState<CreatePostPage> createState() => _CreatePostPageState();
}

class _CreatePostPageState extends ConsumerState<CreatePostPage> {
  final _caption = TextEditingController();

  @override
  void dispose() {
    _caption.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(createPostProvider);
    final notifier = ref.read(createPostProvider.notifier);
    final photo = state.photo;

    // The route refuses a feature already known to be off. This closes a page
    // that was open before the server said so.
    ref.listen(featureSwitchesProvider, (_, next) {
      if (!next.isEnabled(FeatureKeys.social)) context.go(AppRoutes.home);
    });

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenCreateContent),
      body: SafeArea(
        top: false,
        child: ListView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.page),
          children: [
            AppButton(
              label: photo == null
                  ? l10n.createPostChoose
                  : l10n.createPostReplace,
              icon: Symbols.photo_library,
              variant: AppButtonVariant.secondary,
              isLoading: state.isPicking,
              onPressed: notifier.pickPhoto,
            ),
            const SizedBox(height: AppSpacing.md),
            AppButton(
              label: l10n.createPostChooseVideo,
              icon: Symbols.video_library,
              variant: AppButtonVariant.secondary,
              isLoading: state.isCheckingVideo,
              onPressed: notifier.pickVideo,
            ),
            if (state.videoNotice case final notice?) ...[
              const SizedBox(height: AppSpacing.md),
              AppBanner(
                message: switch (notice) {
                  VideoNotice.tooLong => l10n.createPostVideoTooLong,
                  VideoNotice.comingSoon => l10n.createPostVideoSoon,
                  VideoNotice.unreadable => l10n.createPostVideoUnreadable,
                },
                status: notice == VideoNotice.comingSoon
                    ? AppStatus.neutral
                    : AppStatus.error,
              ),
            ],
            if (state.isUnreadable) ...[
              const SizedBox(height: AppSpacing.md),
              AppBanner(
                message: l10n.createPostUnreadable,
                status: AppStatus.error,
              ),
            ],
            if (photo != null) ...[
              const SizedBox(height: AppSpacing.lg),
              AppTabs(
                labels: [l10n.createPostSquare, l10n.createPostPortrait],
                selectedIndex: state.ratio.index,
                onSelected: (index) =>
                    notifier.setRatio(PhotoRatio.values[index]),
              ),
              const SizedBox(height: AppSpacing.md),
              PhotoEditor(
                photo: photo,
                ratio: state.ratio,
                alignment: state.alignment,
                onDrag: notifier.drag,
                onRemove: notifier.removePhoto,
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(
                l10n.createPostDragHint,
                style: Theme.of(context).textTheme.bodySmall!
                    .copyWith(color: AppColors.onSurfaceVariant),
              ),
            ],
            const SizedBox(height: AppSpacing.lg),
            AppTextField(
              label: l10n.createPostCaption,
              hint: l10n.createPostCaptionHint,
              controller: _caption,
              maxLines: 4,
            ),
            const SizedBox(height: AppSpacing.lg),
            AppButton(
              label: l10n.createPostPublish,
              // While a replacement is being read, the old photo is still here.
              onPressed: photo == null || state.isPicking
                  ? null
                  : () {
                      notifier.publish(_caption.text);
                      context.push(
                        AppRoutes.mediaUpload,
                        // "Try again" sends the same caption.
                        extra: _caption.text,
                      );
                    },
            ),
          ],
        ),
      ),
    );
  }
}
