import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_repository.dart';
import 'package:gymhive/features/services/sessions_repository.dart';

/// Stands in for the API in tests only: serves the sample sessions of [FakeServicesRepository], so a booked or full
/// session shows the same on the services and the session screens.
class FakeSessionsRepository implements SessionsRepository {
  FakeSessionsRepository(this._services);

  final FakeServicesRepository _services;

  @override
  Future<List<ServiceSession>> sessions(String serviceId) =>
      _services.sessions(serviceId);
}
