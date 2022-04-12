# Local Debug instructions
`az login`
Then 
`az account set --subscription 'BK Dev/Test' `
Then 
`az deployment group create --resource-group aggint-dev --template-file .\Infrastructure.bicep`