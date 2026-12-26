import 'package:dio/dio.dart';

/// What went wrong with an API call.
enum ApiFailureKind {
  /// The API answered with an error (4xx, 5xx, or `status: false` in the envelope).
  response,

  /// No answer arrived: offline, timeout, refused connection or a TLS failure.
  network,

  /// An answer arrived but the app could not read it (an unexpected shape or a missing payload).
  unreadable,

  /// The app could not make the request, for example because reading the access token failed.
  client,
}

/// A failed API call. API files throw only this type, so features never see Dio.
///
/// [message] is the API's English text, for logs; text shown to the member comes from [code] (S0.10).
class ApiException implements Exception {
  const ApiException({
    required this.kind,
    this.status,
    this.code,
    this.message,
    this.fieldErrors = const {},
  });

  /// Reads a Dio failure: the API's error body when there is one.
  factory ApiException.fromDio(DioException error) {
    final cause = error.error;
    if (cause is ApiException) return cause;
    final response = error.response;
    if (response == null) {
      return const ApiException(kind: ApiFailureKind.network);
    }
    return ApiException.fromBody(response.statusCode, response.data);
  }

  /// Reads an error body: the API envelope (`code`, `message`, `errors`), a problem details body (`title`,
  /// `errors`) or no body at all (401, 403 and 429 often have none).
  factory ApiException.fromBody(int? status, Object? body) {
    if (body is! Map) {
      return ApiException(kind: ApiFailureKind.response, status: status);
    }
    final code = body['code'];
    final message = body['message'] ?? body['title'];
    return ApiException(
      kind: ApiFailureKind.response,
      status: status,
      code: code is String ? code : null,
      message: message is String ? message : null,
      fieldErrors: _fieldErrors(body['errors']),
    );
  }

  /// The code a contract stub answers with while stubs are switched off on the server.
  static const stubDisabledCode = 'Stub.Disabled';

  final ApiFailureKind kind;

  /// HTTP status; null when no answer arrived.
  final int? status;

  /// The API's error code, for example `Shop.OutOfStock`.
  final String? code;
  final String? message;

  /// Validation errors per field (422).
  final Map<String, List<String>> fieldErrors;

  /// The route exists in the contract but is not built on this server yet (501 `Stub.Disabled`).
  bool get isNotBuilt => status == 501 && code == stubDisabledCode;

  static Map<String, List<String>> _fieldErrors(Object? errors) {
    if (errors is! Map) return const {};
    return {
      for (final MapEntry(:key, :value) in errors.entries)
        if (key is String && value is List)
          key: [
            for (final item in value)
              if (item is String) item,
          ],
    };
  }

  @override
  String toString() =>
      'ApiException(${kind.name}, status: $status, code: $code, message: $message)';
}

/// Runs a generated client call and turns every failure into an [ApiException].
Future<T> guard<T>(Future<T> Function() call) async {
  try {
    return await call();
  } on DioException catch (error) {
    throw ApiException.fromDio(error);
  } on FormatException catch (error) {
    throw ApiException(kind: ApiFailureKind.unreadable, message: error.message);
  } on ArgumentError catch (error) {
    // The generated models throw it for a value of the wrong JSON type.
    throw ApiException(
      kind: ApiFailureKind.unreadable,
      message: error.message?.toString(),
    );
  } on TypeError catch (error) {
    // A body of another shape than the document describes fails a generated cast.
    throw ApiException(
      kind: ApiFailureKind.unreadable,
      message: error.toString(),
    );
  }
}

/// The envelope's `payload`, which a successful answer always has.
T requirePayload<T>(T? payload) {
  if (payload == null) {
    throw const ApiException(
      kind: ApiFailureKind.unreadable,
      message: 'The answer has no payload.',
    );
  }
  return payload;
}
