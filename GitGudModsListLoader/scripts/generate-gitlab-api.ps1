$ScriptDir = $PSScriptRoot

kiota generate `
    --openapi "$ScriptDir/gitlab_openapi_v3.yaml" `
    --language CSharp `
    --class-name GitLabClient `
    --namespace-name GitGudModsListLoader.GitLab `
    --output "$ScriptDir/../Generated/GitLab" `
    --include-path "/api/v4/projects/**" `
    --include-path "/api/v4/user"
