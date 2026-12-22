// @ts-check

import { fixupConfigRules } from '@eslint/compat'
import globals from 'globals'
import reactRefresh from 'eslint-plugin-react-refresh'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import js from '@eslint/js'
import { FlatCompat } from '@eslint/eslintrc'
import tseslint from 'typescript-eslint'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)
const compat = new FlatCompat({
    baseDirectory: __dirname,
    recommendedConfig: js.configs.recommended,
    allConfig: js.configs.all,
})

export default tseslint.config(
    [
        {
            ignores: [
                '**/build/',
                '**/node_modules/',
                '**/dist/',
                'public/',
                '**/_source/',
                '**/.prettierrc.js',
                '**/.eslintrc.js',
                '**/env.d.ts',
                '**/eslint.config.mjs',
                '**/postcss.config.cjs',
                '**/tailwind.config.cjs',
            ],
        },
        ...fixupConfigRules(
            compat.extends(
                'eslint:recommended',
                'plugin:import/recommended',
                'plugin:react/recommended',
                'plugin:react-hooks/recommended',
                'prettier',
                'eslint-config-prettier',
            ),
        ),
        {
            plugins: {
                'react-refresh': reactRefresh,
            },

            settings: {
                react: {
                    version: 'detect',
                },

                'import/parsers': {
                    '@typescript-eslint/parser': ['.ts', '.tsx'],
                },

                'import/resolver': {
                    typescript: {
                        project: './tsconfig.eslint.json',
                        alwaysTryTypes: true,
                    },
                },
            },
            rules: {
                'react-refresh/only-export-components': [
                    'warn',
                    {
                        allowConstantExport: true,
                    },
                ],
                'react-hooks/rules-of-hooks': 'off',
                'react/react-in-jsx-scope': 'off',
                'import/first': 'warn',
                'import/default': 'off',
                'import/newline-after-import': 'warn',
                'import/no-named-as-default-member': 'off',
                'import/no-duplicates': 'error',
                'import/no-named-as-default': 0,
                'react/prop-types': 'off',
                'react/jsx-sort-props': [
                    'warn',
                    {
                        callbacksLast: true,
                        shorthandFirst: true,
                        ignoreCase: true,
                        reservedFirst: true,
                        noSortAlphabetically: true,
                    },
                ],
            },
        },
    ],
    tseslint.configs.recommended,
    {
        languageOptions: {
            parserOptions: {
                projectService: true,
                tsconfigRootDir: import.meta.dirname,
            },
        },
    },
    {
        files: ['**/*.tsx', '**/*.ts'],
        rules: {
            '@typescript-eslint/no-unused-expressions': 'off',
        },
    },
    {
        // CommonJS scripts (e.g. .claude skill validators) are Node tooling
        // outside any tsconfig — lint them untyped rather than not at all.
        files: ['**/*.cjs'],
        languageOptions: {
            globals: globals.node,
            parserOptions: {
                projectService: false,
            },
        },
        rules: {
            // require() is the only import form available to .cjs files.
            '@typescript-eslint/no-require-imports': 'off',
        },
    },
    {
        // Node build scripts (scripts/generate-api.mjs) are outside any tsconfig: lint them untyped.
        files: ['scripts/**/*.mjs'],
        languageOptions: {
            globals: globals.node,
            parserOptions: {
                projectService: false,
            },
        },
    },
    {
        // S0.4: the API layer, generated types included, never uses `any`. Pinned here so a later
        // project-wide relaxation cannot open it up.
        files: ['src/infrastructure/api/**/*.ts'],
        rules: {
            '@typescript-eslint/no-explicit-any': 'error',
        },
    },
    {
        // S0.4: only the API layer reads the generated gym types. Features import the thin API files
        // in src/infrastructure/api/gym/ and the types they export.
        files: ['src/**/*.ts', 'src/**/*.tsx'],
        ignores: ['src/infrastructure/api/**'],
        rules: {
            'no-restricted-imports': [
                'error',
                {
                    patterns: [
                        {
                            group: [
                                '@/infrastructure/api/generated',
                                '@/infrastructure/api/generated/*',
                                '**/infrastructure/api/generated',
                                '**/infrastructure/api/generated/*',
                            ],
                            message:
                                'Import the thin API files in @/infrastructure/api/gym/ instead of the generated types.',
                        },
                    ],
                },
            ],
        },
    },
    {
        // kit-owned type namespace; owner-approved single-file exception (2026-11-06).
        files: ['src/kit/types/common.ts'],
        rules: {
            '@typescript-eslint/no-namespace': 'off',
        },
    },
)
