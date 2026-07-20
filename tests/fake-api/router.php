<?php

declare(strict_types=1);

$path = parse_url($_SERVER['REQUEST_URI'] ?? '/', PHP_URL_PATH) ?: '/';
header('Content-Type: application/json');
header('Request-Id: fake-umbraco-request');

if ($path === '/api/v1/posts' && ($_SERVER['REQUEST_METHOD'] ?? 'GET') === 'POST') {
    echo json_encode(['data' => ['id' => 301, 'status' => 'draft', 'version' => 1]], JSON_THROW_ON_ERROR);
    return;
}

if ($path === '/api/v1/posts/301/publish' && ($_SERVER['REQUEST_METHOD'] ?? 'GET') === 'POST') {
    echo json_encode(['data' => ['id' => 401, 'status' => 'queued']], JSON_THROW_ON_ERROR);
    return;
}

http_response_code(404);
echo json_encode(['error' => ['code' => 'not_found']], JSON_THROW_ON_ERROR);
