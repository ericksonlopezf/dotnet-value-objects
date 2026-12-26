// Copyright © Erickson Lopez. MIT License.
const assert = require('assert');
const {
  loadThresholds,
  parseScoreFromDescription,
  parsePackageCountFromDescription,
  evaluateScore,
  verifyMutationGate,
  EXPECTED_PACKAGE_COUNT
} = require('./verify-mutation-gate');

console.log('Running tests for verify-mutation-gate.js (Fail-Closed 4 Invariant Conditions)...\n');

const describe = (name, fn) => fn();
const it = (name, fn) => fn();

describe('verify-mutation-gate unit tests', () => {
  it('loadThresholds loads correct values from stryker-config.json', () => {
    const thresholds = loadThresholds();
    assert.strictEqual(thresholds.high, 100, 'Threshold high should be 100');
    assert.strictEqual(thresholds.low, 98, 'Threshold low should be 98');
    assert.strictEqual(thresholds.break, 95, 'Threshold break should be 95');
    assert.strictEqual(EXPECTED_PACKAGE_COUNT, 14, 'Expected package count should be 14');
    console.log('✅ Test 1 Passed: loadThresholds and EXPECTED_PACKAGE_COUNT');
  });

  it('parseScoreFromDescription and parsePackageCountFromDescription extract metrics accurately', () => {
    assert.strictEqual(parseScoreFromDescription('Stryker: 100% (240/240 killed) - ✅ HIGH'), 100);
    assert.strictEqual(parseScoreFromDescription('Stryker: 98.5% (200/203 killed) - 🟡 LOW'), 98.5);
    assert.strictEqual(parseScoreFromDescription('Stryker: 94.2% - ❌ FAILED'), 94.2);
    assert.strictEqual(parseScoreFromDescription(null), null);
    assert.deepStrictEqual(parsePackageCountFromDescription('Score: 100.00% (14/14 packages >= 95%)'), { passedPackages: 14, totalPackages: 14 });
    assert.strictEqual(parsePackageCountFromDescription('No package count'), null);
    console.log('✅ Test 2 Passed: parseScoreFromDescription & parsePackageCountFromDescription');
  });

  it('evaluateScore correctly categorizes scores and break gate', () => {
    const thresholds = { high: 100, low: 98, break: 95 };
    assert.deepStrictEqual(evaluateScore(100, thresholds), { status: '✅ HIGH', passedBreak: true });
    assert.deepStrictEqual(evaluateScore(98.5, thresholds), { status: '🟡 LOW', passedBreak: true });
    assert.deepStrictEqual(evaluateScore(95.0, thresholds), { status: '🟠 WARNING', passedBreak: true });
    assert.deepStrictEqual(evaluateScore(94.9, thresholds), { status: '❌ FAILED', passedBreak: false });
    console.log('✅ Test 3 Passed: evaluateScore categorizes scores accurately');
  });
});

(async () => {
  // Test 4: Valid fresh 14/14 evidence on main
  {
    const mockContext = { repo: { owner: 'ericksonlopezf', repo: 'dotnet-value-objects' }, sha: 'fresh1234567890' };
    const freshDate = new Date().toISOString();
    const mockGithub = {
      rest: {
        repos: {
          listCommits: async () => ({ data: [{ sha: 'fresh1234567890' }] }),
          getCombinedStatusForRef: async () => ({
            data: {
              statuses: [{
                context: 'mutation-testing/stryker',
                state: 'success',
                description: 'Score: 100.0% (14/14 packages >= 95%) - ✅ HIGH',
                updated_at: freshDate,
                target_url: 'https://github.com/ericksonlopezf/dotnet-value-objects/actions/runs/12345'
              }]
            }
          })
        }
      }
    };
    const outputs = {};
    const res = await verifyMutationGate({ github: mockGithub, context: mockContext, core: { setOutput: (k, v) => { outputs[k] = v; } } });
    assert.strictEqual(res.needsStryker, false);
    assert.strictEqual(res.canProceed, true);
    console.log('✅ Test 4 Passed: reuses valid fresh 14/14 Stryker evidence on main');
  }

  // Test 5: Incomplete package matrix (e.g. 13/13) triggers needs_stryker
  {
    const mockContext = { repo: { owner: 'ericksonlopezf', repo: 'dotnet-value-objects' }, sha: 'partialMatrix123' };
    const freshDate = new Date().toISOString();
    const mockGithub = {
      rest: {
        repos: {
          listCommits: async () => ({ data: [{ sha: 'partialMatrix123' }] }),
          getCombinedStatusForRef: async () => ({
            data: {
              statuses: [{
                context: 'mutation-testing/stryker',
                state: 'success',
                description: 'Score: 100.0% (13/13 packages >= 95%) - ✅ HIGH',
                updated_at: freshDate
              }]
            }
          })
        }
      }
    };
    const res = await verifyMutationGate({ github: mockGithub, context: mockContext, core: { setOutput: () => {} } });
    assert.strictEqual(res.needsStryker, true, 'Incomplete package matrix (< 14) must trigger Stryker');
    console.log('✅ Test 5 Passed: incomplete package matrix (< 14 packages) triggers needs_stryker');
  }

  // Test 6: Condition 1 - No prior run
  {
    const mockContext = { repo: { owner: 'ericksonlopezf', repo: 'dotnet-value-objects' }, sha: 'notfound123' };
    const mockGithub = {
      rest: {
        repos: { listCommits: async () => ({ data: [] }) },
        actions: { listWorkflowRuns: async () => ({ data: { workflow_runs: [] } }) }
      }
    };
    const res = await verifyMutationGate({ github: mockGithub, context: mockContext, core: { setOutput: () => {} } });
    assert.strictEqual(res.needsStryker, true);
    console.log('✅ Test 6 Passed: Condition 1 (No Prior Run) triggers needs_stryker');
  }

  // Test 7: Condition 2 - Expired report (> 7 days TTL)
  {
    const mockContext = { repo: { owner: 'ericksonlopezf', repo: 'dotnet-value-objects' }, sha: 'expired123' };
    const oldDate = new Date(Date.now() - 26 * 24 * 60 * 60 * 1000).toISOString();
    const mockGithub = {
      rest: {
        repos: {
          listCommits: async () => ({ data: [{ sha: 'expired123' }] }),
          getCombinedStatusForRef: async () => ({
            data: { statuses: [{ context: 'mutation-testing/stryker', state: 'success', description: 'Score: 100.0% (14/14 packages >= 95%)', updated_at: oldDate }] }
          })
        }
      }
    };
    const res = await verifyMutationGate({ github: mockGithub, context: mockContext, core: { setOutput: () => {} } });
    assert.strictEqual(res.needsStryker, true);
    console.log('✅ Test 7 Passed: Condition 2 (TTL Expired) triggers needs_stryker');
  }

  // Test 8: Condition 3 - compareCommits throws API error -> Fail-Closed!
  {
    const mockContext = { repo: { owner: 'ericksonlopezf', repo: 'dotnet-value-objects' }, sha: 'targetSha789' };
    const freshDate = new Date().toISOString();
    const mockGithub = {
      rest: {
        repos: {
          listCommits: async () => ({ data: [{ sha: 'baseSha123' }] }),
          getCombinedStatusForRef: async () => ({
            data: { statuses: [{ context: 'mutation-testing/stryker', state: 'success', description: 'Score: 100.0% (14/14 packages >= 95%)', updated_at: freshDate }] }
          }),
          compareCommits: async () => { throw new Error('GitHub API 502 Bad Gateway'); }
        }
      }
    };
    const res = await verifyMutationGate({ github: mockGithub, context: mockContext, core: { setOutput: () => {} } });
    assert.strictEqual(res.needsStryker, true, 'compareCommits error must fail closed');
    assert.strictEqual(res.canProceed, false);
    console.log('✅ Test 8 Passed: compareCommits API error fails closed (needs_stryker=true)');
  }

  // Test 9: Workflow fallback does NOT skip a failing latest run in favor of an older green run
  {
    const mockContext = { repo: { owner: 'ericksonlopezf', repo: 'dotnet-value-objects' }, sha: 'latestFailedSha' };
    const freshDate = new Date().toISOString();
    const mockGithub = {
      rest: {
        repos: { listCommits: async () => ({ data: [] }) },
        actions: {
          listWorkflowRuns: async () => ({
            data: {
              workflow_runs: [
                { id: 2, head_sha: 'latestFailedSha', conclusion: 'failure', updated_at: freshDate },
                { id: 1, head_sha: 'olderGreenSha', conclusion: 'success', updated_at: freshDate }
              ]
            }
          })
        }
      }
    };
    const res = await verifyMutationGate({ github: mockGithub, context: mockContext, core: { setOutput: () => {} } });
    assert.strictEqual(res.needsStryker, true, 'Failing latest workflow run must not be bypassed by older green run');
    console.log('✅ Test 9 Passed: workflow run fallback evaluates runs[0] strictly');
  }

  // Test 10: skip_mutation_gate emergency bypass
  {
    process.env.SKIP_MUTATION_GATE = 'true';
    const mockContext = { repo: { owner: 'ericksonlopezf', repo: 'dotnet-value-objects' }, sha: 'bypass123' };
    const res = await verifyMutationGate({ github: {}, context: mockContext, core: { setOutput: () => {} } });
    assert.strictEqual(res.needsStryker, false);
    assert.strictEqual(res.canProceed, true);
    assert.strictEqual(res.bypassed, true);
    delete process.env.SKIP_MUTATION_GATE;
    console.log('✅ Test 10 Passed: skip_mutation_gate bypass functions correctly');
  }

  console.log('\n🎉 ALL 10 QUALITY GATE TESTS PASSED!\n');
})();
