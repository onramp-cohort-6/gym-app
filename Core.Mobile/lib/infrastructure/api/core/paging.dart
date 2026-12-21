/// One page of an offset-paged list (`page`, `pageSize`; staff lists and catalogues).
class OffsetPage<T> {
  const OffsetPage({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.totalPages,
  });

  final List<T> items;

  /// 1-based.
  final int page;
  final int pageSize;
  final int totalCount;
  final int totalPages;

  bool get hasNextPage => page < totalPages;
}

/// One page of a cursor-paged list (feeds and histories). Pass [nextCursor] back to read the next page.
class CursorPage<T> {
  const CursorPage({required this.items, this.nextCursor});

  final List<T> items;

  /// Null on the last page.
  final String? nextCursor;

  bool get hasMore => nextCursor != null;
}
