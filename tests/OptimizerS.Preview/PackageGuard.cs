using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace OptimizerS.Preview;

internal static class PackageGuard
{
    // Inspect PE metadata, without loading the test assembly or invoking any native methods.
    internal static bool AllowsPreview(string path)
    {
        using var file = File.OpenRead(path);
        using var pe = new PEReader(file);
        var metadata = pe.GetMetadataReader();
        foreach (var handle in metadata.MethodDefinitions)
        {
            var import = metadata.GetMethodDefinition(handle).GetImport();
            if (import.Name.IsNil) continue;
            string name = metadata.GetString(import.Name);
            if (name == "SetFileInformationByHandle" && Path.GetFileName(path) == "OptimizerS.Windows.dll")
            {
                var type = metadata.GetTypeDefinition(metadata.GetMethodDefinition(handle).GetDeclaringType());
                if (metadata.GetString(type.Name) == "CleanupPlan" &&
                    metadata.GetString(type.Namespace) == "OptimizerS.Windows" &&
                    metadata.GetString(metadata.GetModuleReference(import.Module).Name) == "kernel32.dll") continue;
            }
            if (name == "NtSetInformationFile" && Path.GetFileName(path) == "OptimizerS.Windows.dll")
            {
                var declaring = metadata.GetTypeDefinition(metadata.GetMethodDefinition(handle).GetDeclaringType());
                if (metadata.GetString(declaring.Name) == "NtfsVault" &&
                    metadata.GetString(declaring.Namespace) == "OptimizerS.Windows" &&
                    metadata.GetString(metadata.GetModuleReference(import.Module).Name) == "ntdll.dll") continue;
            }
            if (name == "PostMessageW" && Path.GetFileName(path) == "OptimizerS.Windows.dll")
            {
                var type = metadata.GetTypeDefinition(metadata.GetMethodDefinition(handle).GetDeclaringType());
                if (metadata.GetString(type.Name) == "SingleWindowPort" &&
                    metadata.GetString(type.Namespace) == "OptimizerS.Windows" &&
                    metadata.GetString(metadata.GetModuleReference(import.Module).Name) == "user32.dll") continue;
            }
            if (name.StartsWith("PostMessage") || name.StartsWith("SendMessage") ||
                name.StartsWith("MoveFile") || name.StartsWith("DeleteFile") ||
                name.StartsWith("CreateHardLink") || name.StartsWith("CreateSymbolicLink") ||
                name is "CfRegisterSyncRoot" or "CfUnregisterSyncRoot" ||
                name is "SetFileInformationByHandle" or "NtSetInformationFile" or "ZwSetInformationFile"
                    or "TerminateProcess" or "ControlService" or "RmShutdown" or "RmRestart")
                return false;
        }
        foreach (var handle in metadata.MemberReferences)
        {
            var reference = metadata.GetMemberReference(handle);
            if (reference.Parent.Kind != HandleKind.TypeReference) continue;
            string type = metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)reference.Parent).Name);
            string name = metadata.GetString(reference.Name);
            if (type is "File" or "FileInfo" or "Directory" or "DirectoryInfo" &&
                name is "Delete" or "Move" or "MoveTo" or "Replace") return false;
            if (type == "Process" && name is "Kill" or "CloseMainWindow") return false;
        }
        return true;
    }
}
