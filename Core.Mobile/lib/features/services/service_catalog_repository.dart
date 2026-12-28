import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart' as api;

/// `GET /services` and `GET /services/{id}`. The app uses [RealServiceCatalogRepository]; the fake lives in the tests.
abstract interface class ServiceCatalogRepository {
  /// One page of the gym's services, optionally of one [kind]; pass the previous page's cursor for the next one.
  Future<ServicePage> services({ServiceKind? kind, String? cursor});

  /// One service. A service the member cannot see is a 404 (`Service.NotFound`).
  Future<Service> service(String id);
}

class RealServiceCatalogRepository implements ServiceCatalogRepository {
  /// [currency] reads the gym's currency code; null when it cannot be read (the price then shows as a number).
  RealServiceCatalogRepository(this._api, this._currency);

  final api.BookingsApi _api;
  final Future<String?> Function() _currency;

  @override
  Future<ServicePage> services({ServiceKind? kind, String? cursor}) async {
    final page = await _api.services(kind: _kind(kind), cursor: cursor);
    final currency = await _currency();
    return ServicePage(
      items: [
        for (final row in page.items)
          _service(
            id: row.id,
            name: row.name,
            kind: row.kind,
            description: row.description,
            minutes: row.durationMinutes,
            price: row.price,
            approval: row.requiresApproval,
            coaches: row.coaches,
            next: row.nextSession,
            currency: currency,
          ),
      ],
      nextCursor: page.nextCursor,
    );
  }

  @override
  Future<Service> service(String id) async {
    final row = await _api.service(id);
    return _service(
      id: row.id,
      name: row.name,
      kind: row.kind,
      description: row.description,
      minutes: row.durationMinutes,
      price: row.price,
      approval: row.requiresApproval,
      coaches: row.coaches,
      next: row.nextSession,
      space: row.spaceName,
      currency: await _currency(),
    );
  }

  api.ServiceKind? _kind(ServiceKind? kind) => switch (kind) {
    null => null,
    ServiceKind.groupClass => api.ServiceKind.class2,
    ServiceKind.personal => api.ServiceKind.personal,
  };

  Service _service({
    required String id,
    required String name,
    required api.ServiceKind kind,
    required String? description,
    required int minutes,
    required num? price,
    required bool approval,
    required List<api.CoachRef> coaches,
    required api.NextSessionDto? next,
    required String? currency,
    String? space,
  }) => Service(
    id: id,
    name: name,
    kind: kind == api.ServiceKind.personal
        ? ServiceKind.personal
        : ServiceKind.groupClass,
    description: description,
    durationMinutes: minutes,
    price: price?.toDouble(),
    currency: currency,
    requiresApproval: approval,
    coaches: [
      for (final c in coaches)
        Coach(id: c.userId, name: c.displayName, title: c.title),
    ],
    spaceName: space,
    nextSession: next == null
        ? null
        : NextSession(
            id: next.id,
            startsAt: next.startsAtUtc,
            date: next.gymDate,
            time: next.gymStartTime,
            spotsLeft: next.spotsLeft,
          ),
  );
}
