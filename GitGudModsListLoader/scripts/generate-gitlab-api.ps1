$ScriptDir = $PSScriptRoot

kiota generate `
    --openapi "$ScriptDir/gitlab_openapi_v3.yaml" `
    --language CSharp `
    --class-name GitLabClient `
    --namespace-name GitGudModsListLoader.GitLab `
    --output "$ScriptDir/../Generated/GitLab" `
    --include-path "/api/v4/user" `
    --include-path "/api/v4/projects/{id}" `
    --include-path "/api/v4/projects/{id}/releases" `
    --include-path "/api/v4/projects/{id}/repository/files/{file_path}/raw" `
    --include-path "/api/v4/projects/{id}/repository/tags" `
    --include-path "/api/v4/projects/{id}/repository/archive"