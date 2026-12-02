import js from '@eslint/js'
import prettier from 'eslint-config-prettier'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import tseslint from 'typescript-eslint'

/**
 * Shared ESLint contract for every Locora frontend app. Apps re-export this from their
 * own `eslint.config.js`; only genuinely app-specific rules should be added there.
 */
export function createAppEslintConfig({ tsconfigRootDir }) {
  return tseslint.config(
    { ignores: ['dist', 'node_modules'] },
    {
      extends: [js.configs.recommended, ...tseslint.configs.recommendedTypeChecked],
      // The app's tsconfig only covers src; vite.config.ts is typechecked separately.
      files: ['src/**/*.{ts,tsx}'],
      languageOptions: {
        ecmaVersion: 2023,
        parserOptions: {
          // Absolute so the parser resolves these against the *app*, not this package.
          project: [`${tsconfigRootDir}/tsconfig.app.json`],
          tsconfigRootDir,
        },
      },
      plugins: {
        'react-hooks': reactHooks,
        'react-refresh': reactRefresh,
      },
      rules: {
        ...reactHooks.configs.recommended.rules,
        'react-refresh/only-export-components': ['warn', { allowConstantExport: true }],
        '@typescript-eslint/no-unused-vars': ['error', { argsIgnorePattern: '^_' }],
        '@typescript-eslint/consistent-type-imports': 'error',
      },
    },
    prettier,
  )
}
