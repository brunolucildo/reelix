// Jest for the Reelix app (spec 0022). The environment is fixed here, before any module loads,
// so a developer's mobile/.env never reaches the tests and no request can leave the machine.
process.env.EXPO_NO_DOTENV = '1';
process.env.EXPO_PUBLIC_SUPABASE_URL = 'https://test.invalid';
process.env.EXPO_PUBLIC_SUPABASE_PUBLISHABLE_KEY = 'sb_publishable_test';
process.env.EXPO_PUBLIC_API_URL = 'http://localhost:5035';
process.env.TZ = 'America/Sao_Paulo';

/** @type {import('jest').Config} */
module.exports = {
  preset: 'jest-expo',
  setupFilesAfterEnv: ['<rootDir>/jest/setup.ts'],
  // Reanimated 4 and Worklets ship this resolver: it loads their JS implementations instead of the native ones.
  resolver: 'react-native-reanimated/jest/resolver',
  // The most specific alias first, as in tsconfig.json; SVGs are components (react-native-svg-transformer).
  moduleNameMapper: {
    '\\.svg$': '<rootDir>/jest/svg-mock.tsx',
    '^@/assets/(.*)$': '<rootDir>/assets/$1',
    '^@/(.*)$': '<rootDir>/src/$1',
  },
  testMatch: ['<rootDir>/src/**/*.test.ts?(x)'],
  collectCoverageFrom: [
    'src/**/*.{ts,tsx}',
    '!src/**/*.d.ts',
    '!src/types/**',
    '!src/**/*.test.{ts,tsx}',
    '!src/__tests__/**',
    '!src/test-utils/**',
  ],
  coverageReporters: ['text-summary', 'json-summary', 'lcov'],
  // Floor = coverage measured when spec 0029 landed, rounded down (lines 38.65%, statements 37.60%,
  // functions 28.02%, branches 30.57%). Raise it as tests grow; never lower it to pass a PR.
  coverageThreshold: {
    global: { lines: 38, statements: 37, functions: 28, branches: 30 },
  },
};
