import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';

/// Replaces the network in API tests: records every request and answers with [respond].
class FakeHttpAdapter implements HttpClientAdapter {
  FakeHttpAdapter(this.respond);

  final ResponseBody Function(RequestOptions request) respond;
  final requests = <RequestOptions>[];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(options);
    return respond(options);
  }

  @override
  void close({bool force = false}) {}
}

/// A JSON answer.
ResponseBody jsonBody(int status, Object? body) => ResponseBody.fromString(
  jsonEncode(body),
  status,
  headers: {
    Headers.contentTypeHeader: [Headers.jsonContentType],
  },
);

/// An answer without a body, as the API gives for some 401, 403 and 429 answers.
ResponseBody emptyBody(int status) => ResponseBody.fromString('', status);

/// The API envelope around [payload].
Map<String, Object?> ok(Object? payload) => {
  'status': true,
  'message': null,
  'code': null,
  'errors': null,
  'payload': payload,
};
