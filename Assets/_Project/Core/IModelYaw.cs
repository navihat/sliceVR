namespace SliceVR.Core
{
    /// <summary>Góc xoay ngang tuyệt đối so với tư thế ban đầu của mô hình, tính bằng độ.</summary>
    public interface IModelYaw
    {
        void SetModelRotationYaw(float yawDegrees);
    }
}
