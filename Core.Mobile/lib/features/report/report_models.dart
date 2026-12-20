/// What can be reported. Posts, reels and stories are all `Posts` in the data
/// model, so they share one target type (`ReportCases.TargetType`).
enum ReportTarget { post, comment, message }

/// Reads the `type` of the report route. Reels and stories are posts.
ReportTarget? reportTargetOf(String? type) => switch (type) {
  'post' || 'reel' || 'story' => ReportTarget.post,
  'comment' => ReportTarget.comment,
  'message' => ReportTarget.message,
  _ => null,
};

/// `Reports.Reason`.
enum ReportReason { spam, harassment, inappropriate, other }

/// Longest "additional details" text the app sends.
const reportDetailsMaxLength = 500;

enum ReportOutcome { submitted, alreadyReported, failed }
