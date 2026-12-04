# Building the Documentation

The documentation is generated with [DocFX](https://dotnet.github.io/docfx/) from the source code's XML comments and the Markdown files in `docs/`.

## 1. Install DocFX

Requires the [.NET SDK](https://dotnet.microsoft.com/download) 8.0+.

```bash
dotnet tool install -g docfx
```

## 2. Initialize DocFX

From the repo root:

```bash
docfx init
```

Accept the defaults. This creates `docs/` containing `docfx.json`, `index.md` and `toc.yml`.

## 3. Build and preview

```bash
cd docs
docfx docfx.json --serve
```

Open <http://localhost:8080>. To use another port, add `--port <number>`, 
for example `--port 5000`. To build without serving, leave out `--serve`. 
The site output folder is `docs/_site/`.