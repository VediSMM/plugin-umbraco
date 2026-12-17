import assert from 'node:assert/strict';
import fs from 'node:fs';
import test from 'node:test';
import vm from 'node:vm';

const source = fs.readFileSync(new URL('../src/VediSMM.Umbraco/App_Plugins/VediSMM/backoffice/vedismm.controller.js', import.meta.url), 'utf8');

function createController({ saved = null, currentUserPromise = Promise.resolve({ id: 9 }), throwOnRemove = false, responseError = null, nativeResponse = null } = {}) {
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
      return Promise.resolve({ data: nativeResponse || { postId: 123, requestId: 'request-1', status: 'draft' } });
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

  assert.equal(controller.message, 'Draft created. Nothing was published.');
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

test('Russian panel opens a draft and never publishes without a selected, confirmed account', async () => {
  const { controller, requests } = createController({currentUserPromise: Promise.resolve({id: 9, locale: 'ru-RU'})});
  await Promise.resolve();
  await controller.submit('publish');
  assert.equal(requests.length, 0);
  await controller.submit('draft');
  assert.match(controller.message, /Черновик создан/);
  assert.equal(controller.actionUrl, 'https://vedismm.ru/app/posts/123/edit');
  controller.accountId = 15;
  controller.confirmed = true;
  await controller.submit('publish');
  assert.equal(requests[1].body.selection.accountIds[0], 15);
  assert.equal(controller.confirmed, false);
  assert.match(controller.message, /очередь/);
});

test('accepts the Umbraco 13 JSON response and shows the edit link', async () => {
  const { controller } = createController({ nativeResponse: { PostId: 301, Status: 'draft' } });
  await controller.submit('draft');
  assert.equal(controller.actionUrl, 'https://vedismm.ru/app/posts/301/edit');
  assert.equal(controller.message, 'Draft created. Nothing was published.');
});

test('VK message button is explicit and saves only a draft until photos are added', async () => {
  const { controller, requests } = createController();
  await Promise.resolve();
  controller.tracking.vkMessageButton = true;
  controller.accountId = 17;
  controller.confirmed = true;
  await controller.submit('publish');
  assert.equal(requests.length, 0);
  await controller.submit('draft');
  assert.equal(requests[0].body.selection.vkMessageButton, true);
});
