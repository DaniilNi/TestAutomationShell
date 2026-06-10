const path = require('path');

class LiveReporter {
  onTestBegin(test) {
    // Получаем относительный путь к спецификации для чистоты
    const absolutePath = test.location.file;
    const projectRoot = process.cwd();
    let relPath = path.relative(projectRoot, absolutePath).replace(/\\/g, '/');
    if (!relPath.startsWith('tests/')) {
      relPath = 'tests/' + relPath;
    }
    console.log('[LIVE-EVENT] ' + JSON.stringify({
      event: 'testBegin',
      title: test.title,
      file: relPath
    }));
  }

  onTestEnd(test, result) {
    const absolutePath = test.location.file;
    const projectRoot = process.cwd();
    let relPath = path.relative(projectRoot, absolutePath).replace(/\\/g, '/');
    if (!relPath.startsWith('tests/')) {
      relPath = 'tests/' + relPath;
    }
    console.log('[LIVE-EVENT] ' + JSON.stringify({
      event: 'testEnd',
      title: test.title,
      file: relPath,
      status: result.status,
      duration: result.duration,
      error: result.error ? {
        message: result.error.message,
        stack: result.error.stack
      } : null
    }));
  }

  onExit() {
    console.log('[LIVE-EVENT] ' + JSON.stringify({
      event: 'runEnd'
    }));
  }
}

module.exports = LiveReporter;
