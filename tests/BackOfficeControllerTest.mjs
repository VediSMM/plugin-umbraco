import assert from 'node:assert/strict';
import fs from 'node:fs';
import test from 'node:test';
import vm from 'node:vm';

const source = fs.readFileSync(new URL('../src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.controller.js', import.meta.url), 'utf8');

function createController({ saved = null, currentUserPromise = Promise.resolve({ id: 9 }), throwOnRemove = false, responseError = null } = {}) {
  let factory;
  const requests = [];
  const values = new Map(saved === null ? [] : [['vedismm.tracking.9.42', saved]]);
  const storage = {
    getItem(key) { return values.get(key) ?? null; },
    setItem(key, value) { values.set(key, value); },
    removeItem(key) {
      if (throwOnRemove) {
        throw new Error('storage blocked');
      }
      values.delete(key);
    }
  };
  const angular = {
    module() {
      return {
        controller(name, candidate) {
          assert.equal(name, 'VediSMM.BackOfficeController');
          factory = candidate;
        }
      };
    },
    fromJson: JSON.parse,
    toJson: JSON.stringify
  };

  vm.runInNewContext(source, { angular });
  const controller = {};
  const $http = {
    post(url, body) {
      requests.push({ url, body });
      if (responseError !== null) return Promise.reject(responseError);
      return Promise.resolve({ data: { requestId: 'request-1', status: 'draft' } });
    }
  };
  factory.call(controller, $http, { sessionStorage: storage }, { current: { id: 42 } }, {
    getCurrentUser() { return currentUserPromise; }
  });

  return { controller, requests, values };
}

test('repopulates only strict user/content tracking booleans', async () => {
  const { controller } = createController({ saved: '{"shortenLinks":true,"addSource":true}' });
  await Promise.resolve();

  assert.deepEqual(JSON.parse(JSON.stringify(controller.tracking)), { shortenLinks: true, addSource: true });

  const invalid = createController({ saved: '{"shortenLinks":"1","addSource":true,"url":"https://example.com/?token=x"}' });
  await Promise.resolve();
  assert.deepEqual(JSON.parse(JSON.stringify(invalid.controller.tracking)), { shortenLinks: false, addSource: false });
});

test('clears dependent source and persists only two booleans', async () => {
  const { controller, values } = createController();
  await Promise.resolve();

  controller.tracking = { shortenLinks: false, addSource: true };
  controller.trackingChanged();

  assert.deepEqual(controller.tracking, { shortenLinks: false, addSource: false });
  assert.equal(values.get('vedismm.tracking.9.42'), '{"shortenLinks":false,"addSource":false}');
});

test('submits strict nested selection and clears state only after success', async () => {
  const { controller, requests, values } = createController();
  await Promise.resolve();
  controller.tracking = { shortenLinks: true, addSource: true };

  await controller.submit('draft');

  assert.deepEqual(JSON.parse(JSON.stringify(requests)), [{
    url: '/umbraco/backoffice/vedismm/vedismm/submit',
    body: {
      contentId: 42,
      action: 'draft',
      selection: {
        accountIds: [],
        groupIds: [],
        mediaIds: [],
        shortenLinks: true,
        addSource: true
      }
    }
  }]);
  assert.equal(values.has('vedismm.tracking.9.42'), false);
});

test('blocked session removal cannot turn a successful submission into failure', async () => {
  const { controller } = createController({ throwOnRemove: true });
  await Promise.resolve();

  await controller.submit('draft');

  assert.equal(controller.message, 'VediSMM request queued: request-1');
});

test('late user loading preserves edits and submission waits to clean the resolved key', async () => {
  let resolveUser;
  const currentUserPromise = new Promise((resolve) => { resolveUser = resolve; });
  const edited = createController({
    saved: '{"shortenLinks":false,"addSource":false}',
    currentUserPromise
  });
  edited.controller.tracking = { shortenLinks: true, addSource: true };
  edited.controller.trackingChanged();
  resolveUser({ id: 9 });
  await currentUserPromise;
  await Promise.resolve();
  assert.deepEqual(JSON.parse(JSON.stringify(edited.controller.tracking)), { shortenLinks: true, addSource: true });
  assert.equal(edited.values.get('vedismm.tracking.9.42'), '{"shortenLinks":true,"addSource":true}');

  let resolveSecondUser;
  const secondUserPromise = new Promise((resolve) => { resolveSecondUser = resolve; });
  const submitted = createController({
    saved: '{"shortenLinks":true,"addSource":true}',
    currentUserPromise: secondUserPromise
  });
  const submitPromise = submitted.controller.submit('draft');
  assert.equal(submitted.requests.length, 0);
  resolveSecondUser({ id: 9 });
  await submitPromise;
  assert.equal(submitted.values.has('vedismm.tracking.9.42'), false);
});

test('displays a reconnect action and keeps the options available for retry', async () => {
  const { controller, values } = createController({
    saved: '{"shortenLinks":true,"addSource":true}',
    responseError: { data: { code: 'inactive_account' } },
  });
  await Promise.resolve();
  await controller.submit('draft');
  assert.match(controller.message, /reconnect/);
  assert.equal(controller.actionUrl, 'https://vedismm.ru/app/accounts');
  assert.equal(values.get('vedismm.tracking.9.42'), '{"shortenLinks":true,"addSource":true}');
});
