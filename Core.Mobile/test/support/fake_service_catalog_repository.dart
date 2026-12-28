import 'package:gymhive/features/services/service_catalog_repository.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_repository.dart';

/// Stands in for the API in tests only: serves the sample services of [FakeServicesRepository] in one page.
class FakeServiceCatalogRepository implements ServiceCatalogRepository {
  FakeServiceCatalogRepository(this._services);

  final FakeServicesRepository _services;

  @override
  Future<ServicePage> services({ServiceKind? kind, String? cursor}) async {
    final all = await _services.services();
    return ServicePage(
      items: [
        for (final s in all)
          if (kind == null || s.kind == kind) s,
      ],
    );
  }

  @override
  Future<Service> service(String id) => _services.service(id);
}
