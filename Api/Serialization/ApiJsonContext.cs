using System.Text.Json;
using System.Text.Json.Serialization;
using Shared;

namespace Api.Serialization;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(VehicleMakeResponse[]))]
[JsonSerializable(typeof(CarSearchResponse[]))]
[JsonSerializable(typeof(UserResponse))]
[JsonSerializable(typeof(AuthResponse))]
[JsonSerializable(typeof(ViewAsResponse))]
[JsonSerializable(typeof(PostResponse[]))]
[JsonSerializable(typeof(IReadOnlyList<PostResponse>))]
[JsonSerializable(typeof(PostDetailsResponse))]
[JsonSerializable(typeof(GlobalConfig))]
[JsonSerializable(typeof(AdminUserResponse[]))]
[JsonSerializable(typeof(IReadOnlyList<AdminUserResponse>))]
[JsonSerializable(typeof(RegistrationErrorResponse))]
[JsonSerializable(typeof(RegisterRequest))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(UpdateProfileRequest))]
[JsonSerializable(typeof(ChangePasswordRequest))]
[JsonSerializable(typeof(CreatePostRequest))]
[JsonSerializable(typeof(CreateCommentRequest))]
[JsonSerializable(typeof(LikeResponse))]
[JsonSerializable(typeof(UpdateUserRoleRequest))]
[JsonSerializable(typeof(UpdateUserDisabledRequest))]
[JsonSerializable(typeof(ImageResponse))]
[JsonSerializable(typeof(UserProfileResponse))]
[JsonSerializable(typeof(ProfileCommentResponse))]
[JsonSerializable(typeof(IReadOnlyList<ProfileCommentResponse>))]
[JsonSerializable(typeof(GarageCarResponse))]
[JsonSerializable(typeof(IReadOnlyList<GarageCarResponse>))]
[JsonSerializable(typeof(TopGarageCarResponse[]))]
[JsonSerializable(typeof(IReadOnlyList<TopGarageCarResponse>))]
[JsonSerializable(typeof(AddGarageCarRequest))]
[JsonSerializable(typeof(UpdateProfileRequest))]
public sealed partial class ApiJsonContext : JsonSerializerContext;

