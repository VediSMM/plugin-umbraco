<?php

declare(strict_types=1);

$root = dirname(__DIR__);
$files = [];
foreach (['src', 'tests'] as $directory) {
    $path = $root . '/' . $directory;
    if (!is_dir($path)) {
        continue;
    }
    $iterator = new RecursiveIteratorIterator(new RecursiveDirectoryIterator($path));
    foreach ($iterator as $file) {
        if ($file->isFile() && in_array($file->getExtension(), ['cs', 'json', 'html', 'js', 'php'], true)) {
            $files[] = $file->getPathname();
        }
    }
}
sort($files, SORT_STRING);
foreach ($files as $file) {
    $contents = (string) file_get_contents($file);
    if (trim($contents) === '') {
        echo "Empty file: {$file}\n";
        exit(1);
    }
    $forbiddenFixture = 'secret' . '-token';
    if ($file !== $root . '/src/VediSMM.Umbraco/App_Plugins/VediSMM/package.manifest' && str_contains($contents, $forbiddenFixture)) {
        echo "Secret fixture leaked into package source: {$file}\n";
        exit(1);
    }
}
echo 'Static analysis checked ' . count($files) . " source files.\n";
