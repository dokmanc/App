import eslint from "@eslint/js";
import tseslint from "typescript-eslint";

export default tseslint.config(
    eslint.configs.recommended,
    tseslint.configs.recommended,
    {
        files: ["src/App.Web/Scripts/**/*.ts"],
        languageOptions: {
            parserOptions: {
                project: "./src/App.Web/tsconfig.json",
                tsconfigRootDir: import.meta.dirname,
            },
        },
    },
);
